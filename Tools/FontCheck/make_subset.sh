#!/bin/bash
# usage: make_subset.sh <NotoSansCJKsc-Regular.otf> <output.otf>   (needs hb-subset from HarfBuzz)
# To cover characters outside GB2312, add their code points in make_unicodes.py first.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"; list="$(mktemp)"; trap 'rm -f "$list"' EXIT
python3 "$here/make_unicodes.py" > "$list"
hb-subset "$1" --unicodes-file="$list" --no-hinting --layout-features=kern \
  --drop-tables+=BASE,DSIG,GSUB,VORG,vhea,vmtx --name-IDs='*' -o "$2"
ls -l "$2"
