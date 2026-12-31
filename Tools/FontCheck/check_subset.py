# usage: check_subset.py <subset.otf> <source.otf> <unicodes.txt> <CjkUiFontAssetBuilder.cs>   (needs fontTools)
import re, sys
from fontTools.ttLib import TTFont
sub, src, uni, builder = sys.argv[1:5]
want = {int(x, 16) for x in open(uni).read().split()}
s, o = TTFont(sub), TTFont(src, lazy=True)
cs, co = set(s.getBestCmap()), set(o.getBestCmap())
print('requested', len(want), '| in subset', len(cs & want), '| requested but absent upstream too:', [f'U+{c:04X} {chr(c)}' for c in sorted(want - co)], '| lost by subsetting:', len((want & co) - cs), '| extra', [f'U+{c:04X}' for c in sorted(cs - want)])
default = re.search(r'DefaultCharacterSet\s*=\s*"([^"]*)"', open(builder, encoding='utf-8-sig').read()).group(1)
print('DefaultCharacterSet unique chars', len(set(default)), '| missing from subset:', [c for c in sorted(set(default)) if ord(c) not in cs])
for i in (0, 1, 4, 5, 6, 7, 8, 9, 11, 13, 14):
    v = s['name'].getDebugName(i)
    print(f'  name[{i}]', v)
print('tables', [t for t in s.keys() if t != 'GlyphOrder'], '| fsType', s['OS/2'].fsType)
