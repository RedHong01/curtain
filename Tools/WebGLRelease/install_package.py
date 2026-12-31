#!/usr/bin/env python3
"""Replace the published Curtain WebGL package inside one website curtain-play folder.

usage: install_package.py <package> <fonts folder> <website>/<public|docs>/curtain-play [--apply]

Dry run unless --apply is given. Removes only the Build files that the current index.html loads and that the new
package does not contain. Everything else stays, including numbered duplicates such as "Curtain_Web 2.data": Git
ignores those, so they could not be restored. Never runs git.
"""
import hashlib, os, re, shutil, sys

LICENSES = ["NotoSansCJKsc-OFL.txt", "Bayon-OFL.txt"]


def tree(root):
    return {os.path.relpath(os.path.join(d, f), root): os.path.getsize(os.path.join(d, f))
            for d, _, files in os.walk(root) for f in files}


def sha(path):
    h = hashlib.sha1()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def build_files(root):
    """The four Build files that index.html loads."""
    html = open(os.path.join(root, "index.html"), encoding="utf-8").read()
    names = set(re.findall(
        r"(?:Build/|buildUrl\s*\+\s*['\"]/?)([\w.-]+\.(?:loader\.js|data|framework\.js|wasm))", html))
    if len(names) != 4:
        raise SystemExit(f"{root}/index.html should load 4 Build files, found {sorted(names)}")
    return [f"Build/{n}" for n in sorted(names)]


def check(root):
    for f in build_files(root):
        if not os.path.isfile(os.path.join(root, f)):
            raise SystemExit(f"{root} is missing {f}")


def main():
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    package, fonts, target = (os.path.abspath(p) for p in sys.argv[1:4])
    if os.path.basename(target) != "curtain-play" or not os.path.isdir(target):
        raise SystemExit(f"not a curtain-play folder: {target}")
    check(package)
    new = {f: os.path.join(package, f) for f in tree(package) if not os.path.basename(f).startswith(".")}
    new.update({f"licenses/{n}": os.path.join(fonts, n) for n in LICENSES})

    before = tree(target)
    remove = [f for f in build_files(target) if f in before and f not in new]
    keep = sorted(set(before) - set(remove) - set(new))
    for f in remove:
        print(f"  remove   {before[f]:>11,}  {f}")
    for f, src in sorted(new.items()):
        print(f"  {'replace' if f in before else 'add    '}  {os.path.getsize(src):>11,}  {f}")
    print(f"  untouched: {len(keep)} file(s): {', '.join(keep)}")
    if "--apply" not in sys.argv[4:]:
        print("dry run: nothing changed")
        return

    for f, src in new.items():
        dst = os.path.join(target, f)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copyfile(src, dst)
        os.chmod(dst, 0o644)
    for f in remove:
        os.remove(os.path.join(target, f))
    check(target)
    after = tree(target)
    assert all(sha(src) == sha(os.path.join(target, f)) for f, src in new.items()), "copy mismatch"
    assert not any(f in after for f in remove), "old Build files still present"
    assert all(after.get(f) == before[f] for f in keep), "an unrelated file changed"
    print(f"installed into {target}")


main()
