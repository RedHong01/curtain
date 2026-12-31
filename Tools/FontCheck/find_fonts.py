# usage: find_fonts.py <repo root>   (needs fontTools)
# Lists every font file in the current repository contents by magic number (extension ignored), with family and license.
import io, os, subprocess, sys
from fontTools.ttLib import TTFont, TTCollection
root = sys.argv[1]
ls = lambda *a: subprocess.run(['git', '-C', root, 'ls-files', '-z', *a], capture_output=True, check=True).stdout.decode().split('\0')[:-1]
files = sorted({f for f in ls() + ls('--others', '--exclude-standard') if not f.startswith(('Library 2/', 'Library/'))})
magic = {b'\0\1\0\0', b'OTTO', b'ttcf', b'true', b'typ1', b'wOFF', b'wOF2', b'%!PS'}
n = 0
for f in files:
    p = os.path.join(root, f)
    if not os.path.isfile(p) or os.path.islink(p): continue
    n += 1
    with open(p, 'rb') as h: head = h.read(4)
    if head not in magic and not f.lower().endswith(('.ttf', '.otf', '.ttc', '.woff', '.woff2', '.dfont')): continue
    try:
        fonts = TTCollection(p).fonts if head == b'ttcf' else [TTFont(p, lazy=True)]
        nm = fonts[0]['name']; print(f"{os.path.getsize(p):>10}  {f}\n            family={nm.getDebugName(1)!r} version={nm.getDebugName(5)!r}\n            license={(nm.getDebugName(13) or 'none in file')[:110]!r}")
    except Exception as e: print(f'{os.path.getsize(p):>10}  {f}  (not a parseable font: {type(e).__name__})')
print('files scanned:', n)
