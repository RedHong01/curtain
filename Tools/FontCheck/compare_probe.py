# usage: compare_probe.py <name> <probe output dir> [<name> <dir> ...]; use the names old-font and new-font to also compare layout
# Text-level comparison of probe runs: tofu counts per run, and layout shift of the new font against the old font.
import csv, sys, os
def load(d):
    # A label's text may itself contain line breaks, so glue physical lines together until a row has every column.
    lines = open(os.path.join(d, 'texts.tsv'), encoding='utf-8-sig').read().split('\n'); head = lines[0].split('\t'); rows, buf = [], ''
    for l in lines[1:]:
        buf = buf + '\\n' + l if buf else l
        parts = buf.split('\t')
        if len(parts) == len(head): rows.append(dict(zip(head, parts))); buf = ''
        elif len(parts) > len(head): raise SystemExit('unparseable row: ' + buf[:200])
    return rows
names = sys.argv[1::2]; dirs = sys.argv[2::2]; runs = {n: load(d) for n, d in zip(names, dirs)}
for n, r in runs.items():
    bad = [x for x in r if int(x['missing'])]
    print(f"{n:10s} labels={len(r)} labels-with-missing-glyphs={len(bad)} missing-chars={sum(int(x['missing']) for x in r)} overflow={sum(x['overflow']=='YES' for x in r)} fonts={sorted({x['font'] for x in r})}")
    for x in bad[:4]: print('     e.g.', x['step'], '|', x['object'], '|', x['text'], '->', x['rendered'])
if 'old-font' in runs and 'new-font' in runs:
    key = lambda x: (x['step'], x['object'], x['text']); old = {key(x): x for x in runs['old-font']}
    print(f"\n{'step':24s} {'object':24s} {'text':26s} size  width old->new (box)   glyph-center shift px@1080p  overflow")
    for x in runs['new-font']:
        o = old.get(key(x))
        if not o or not any(ord(c) > 0x2e7f for c in x['text']): continue
        dy = (float(x['glyphMinY']) + float(x['glyphMaxY']) - float(o['glyphMinY']) - float(o['glyphMaxY'])) / 2
        print(f"{x['step']:24s} {x['object'][:24]:24s} {x['text'][:24]:26s} {x['fontSize']:>5s} {o['prefW']:>6s}->{x['prefW']:<6s} ({x['rectW']})  {dy:+6.1f}  {x['overflow']}")
