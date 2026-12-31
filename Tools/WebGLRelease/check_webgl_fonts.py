#!/usr/bin/env python3
"""List embedded fonts and search for a string in a Unity WebGL .data package.

Unpacks UnityWebData1.0, decompresses every UnityFS block (LZ4 / LZ4HC / LZMA),
then (1) counts a needle per inner file in ASCII and UTF-16 and (2) finds every
embedded sfnt / ttc font and prints its name-table identity.

usage: check_webgl_fonts.py <package.data> [needle ...]
"""
import ctypes, lzma, re, struct, sys

_lib = ctypes.CDLL("/usr/lib/libcompression.dylib")
_lib.compression_decode_buffer.restype = ctypes.c_size_t
_lib.compression_decode_buffer.argtypes = [
    ctypes.c_char_p, ctypes.c_size_t, ctypes.c_char_p, ctypes.c_size_t, ctypes.c_void_p, ctypes.c_int]
LZ4_RAW = 0x101


def lz4(src, size):
    # One spare byte lets us notice output that is longer than declared.
    out = ctypes.create_string_buffer(size + 1)
    n = _lib.compression_decode_buffer(out, size + 1, src, len(src), None, LZ4_RAW)
    if n != size:
        raise ValueError(f"lz4 block decoded to {n}, expected {size}")
    return out.raw[:size]


def unpack(kind, src, size):
    kind &= 0x3F
    if kind == 0:
        return src
    if kind == 1:
        props, dict_size = src[0], struct.unpack("<I", src[1:5])[0]
        lc = props % 9; rest = props // 9
        flt = [{"id": lzma.FILTER_LZMA1, "dict_size": dict_size, "lc": lc, "lp": rest % 5, "pb": rest // 5}]
        return lzma.LZMADecompressor(lzma.FORMAT_RAW, filters=flt).decompress(src[5:], size)
    if kind in (2, 3):
        return lz4(src, size)
    raise ValueError(f"unsupported compression {kind}")


def cstr(b, p):
    e = b.index(b"\0", p)
    return b[p:e], e + 1


def unityfs(b):
    p = 8
    ver = struct.unpack(">I", b[p:p + 4])[0]; p += 4
    _, p = cstr(b, p); _, p = cstr(b, p)
    _, csz, usz, flags = struct.unpack(">QIII", b[p:p + 20]); p += 20
    if ver >= 7:
        p = (p + 15) & ~15
    if flags & 0x80:
        info = b[len(b) - csz:]
    else:
        info = b[p:p + csz]; p += csz
    info = unpack(flags, info, usz)
    if flags & 0x200:
        p = (p + 15) & ~15
    q = 16
    count = struct.unpack(">I", info[q:q + 4])[0]; q += 4
    out, kinds = [], {}
    for _ in range(count):
        u, c, f = struct.unpack(">IIH", info[q:q + 10]); q += 10
        out.append(unpack(f, b[p:p + c], u)); p += c
        kinds[f & 0x3F] = kinds.get(f & 0x3F, 0) + 1
    stream = b"".join(out)
    n = struct.unpack(">I", info[q:q + 4])[0]; q += 4
    for _ in range(n):
        off, size, _f = struct.unpack(">QQI", info[q:q + 20]); q += 20
        name, q = cstr(info, q)
        yield name.decode(), stream[off:off + size], kinds


def inner_files(path):
    d = open(path, "rb").read()
    if not d.startswith(b"UnityWebData1.0\0"):
        raise SystemExit("not an uncompressed UnityWebData1.0 file")
    i = 16
    end = struct.unpack("<I", d[i:i + 4])[0]; i += 4
    while i < end:
        off, size, n = struct.unpack("<III", d[i:i + 12]); i += 12
        name = d[i:i + n].decode(); i += n
        body = d[off:off + size]
        if body.startswith(b"UnityFS\0"):
            for sub, blob, kinds in unityfs(body):
                yield f"{name}!{sub}", blob, kinds
        else:
            yield name, body, None


def names(b, base, start):
    nt = struct.unpack(">H", b[start + 4:start + 6])[0]
    if not 4 <= nt <= 64:
        return None
    tables = {}
    for k in range(nt):
        r = b[start + 12 + 16 * k:start + 28 + 16 * k]
        if len(r) < 16 or not re.fullmatch(rb"[ -~]{4}", r[:4]):
            return None
        tables[r[:4]] = struct.unpack(">II", r[8:16])
    if b"name" not in tables or b"head" not in tables or b"cmap" not in tables:
        return None
    t = base + tables[b"name"][0]
    _, cnt, so = struct.unpack(">HHH", b[t:t + 6])
    got = {}
    for k in range(min(cnt, 2000)):
        pid, _e, _l, nid, ln, o = struct.unpack(">6H", b[t + 6 + 12 * k:t + 18 + 12 * k])
        raw = b[t + so + o:t + so + o + ln]
        if nid in (1, 4, 6, 13) and nid not in got:
            s = raw.decode("utf-16-be" if pid in (0, 3) else "latin-1", "replace")
            got[nid] = " ".join(s.split())[:90]
    size = max(o + l for o, l in tables.values())
    return got, size, len(tables)


def fonts(b):
    seen = set()
    for m in re.finditer(rb"ttcf|OTTO|true|\x00\x01\x00\x00", b):
        s = m.start()
        try:
            if m.group() == b"ttcf":
                n = struct.unpack(">I", b[s + 8:s + 12])[0]
                if not 1 <= n <= 64:
                    continue
                for k in range(n):
                    o = struct.unpack(">I", b[s + 12 + 4 * k:s + 16 + 4 * k])[0]
                    r = names(b, s, s + o)
                    if r:
                        seen.add(s + o)
                        yield s, f"TTC[{k}]", r
            elif s not in seen:
                r = names(b, s, s)
                if r:
                    yield s, m.group().decode("latin-1") if m.group() in (b"OTTO", b"true") else "TrueType", r
        except (struct.error, ValueError):
            continue


def main():
    path, needles = sys.argv[1], sys.argv[2:] or ["Hiragino"]
    raw = open(path, "rb").read()
    print(f"{path}\n  bytes: {len(raw):,}")
    total = {n: 0 for n in needles}
    for n in needles:
        print(f"  raw grep '{n}': {len(re.findall(re.escape(n).encode(), raw, re.I))}")
    del raw
    listed = 0
    for name, blob, kinds in inner_files(path):
        extra = f"  blocks by compression {kinds}" if kinds else ""
        print(f"  - {name}: {len(blob):,}{extra}")
        for n in needles:
            a = len(re.findall(re.escape(n).encode(), blob, re.I))
            u = len(re.findall(re.escape(n).encode("utf-16-le"), blob, re.I)) + \
                len(re.findall(re.escape(n).encode("utf-16-be"), blob, re.I))
            total[n] += a + u
            if a or u:
                m = re.search(re.escape(n).encode(), blob, re.I)
                ctx = re.sub(rb"[^ -~]", b".", blob[max(0, m.start() - 30):m.end() + 40]).decode() if m else ""
                print(f"      '{n}': ascii {a}, utf16 {u}   e.g. {ctx}")
        for off, kind, (nm, size, nt) in fonts(blob):
            listed += 1
            print(f"      FONT @{off:#x} {kind} ~{size:,} B: {nm.get(4) or nm.get(1)} | ps={nm.get(6)} | license={nm.get(13, '-')}")
    print(f"  fonts found: {listed}")
    for n, c in total.items():
        print(f"  RESULT '{n}' after decompression: {c} hit(s)")


main()
