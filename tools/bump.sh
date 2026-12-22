#!/usr/bin/env bash
# 版本号单点化：只改 quick-quake.hta 里的两处，其它地方（界面右上角、hta:application）都从它读。
# 用法：tools/bump.sh 1.2.0
set -euo pipefail

ver="${1:-}"
if [[ ! "$ver" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "用法: tools/bump.sh <major.minor.patch>   例: tools/bump.sh 1.2.0" >&2
  exit 1
fi

root="$(cd "$(dirname "$0")/.." && pwd)"
hta="$root/quick-quake.hta"

before=$(grep -o 'var VERSION = "[^"]*"' "$hta")
python3 - "$hta" "$ver" <<'PY'
import io, re, sys
p, ver = sys.argv[1], sys.argv[2]
s = io.open(p, encoding='utf-8-sig').read()
s2 = re.sub(r'    version="[0-9.]+"', '    version="%s"' % ver, s, count=1)
s2 = re.sub(r'var VERSION = "[^"]*"', 'var VERSION = "%s"' % ver, s2, count=1)
if s2 == s:
    sys.exit("没找到版本号，检查 quick-quake.hta 是否被改动过")
io.open(p, 'w', encoding='utf-8-sig', newline='').write(s2)
PY

echo "版本: ${before#var VERSION = }  ->  \"$ver\""
echo
echo "还要手动做两件事："
echo "  1. CHANGELOG.md 顶部加一节 '## $ver — $(date +%F)'"
echo "  2. git add -A && git commit -m '$ver: …' && git tag v$ver"
echo "     git archive v$ver -o quick-quake-$ver.zip"
