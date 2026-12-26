#!/bin/bash
# 生成整本教程的 PDF：bash tools/pdf/build.sh
# 依赖（沙箱重置后要重装）：
#   marked：   mkdir -p /projects/sandbox/.tools/pdf && cd /projects/sandbox/.tools/pdf && npm i marked@15
#   pypdf：    pip install --target /projects/sandbox/.tools/pdf/py pypdf
#   字体 Noto Sans SC 在 /projects/sandbox/.tools/home/.fonts
set -e
cd "$(dirname "$0")/../.."
export HOME=/projects/sandbox/.tools/home
export PDFMOD=/projects/sandbox/.tools/pdf/node_modules
export PWCORE=$(npm root -g)/@playwright/mcp/node_modules/playwright-core
export CHROME=/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell
export PYTHONPATH=/projects/sandbox/.tools/pdf/py
OUT="$PWD/Teams世纪互联版教程.pdf"
TMP=/projects/sandbox/.tools/tmp/pages.json
rm -f "$TMP"
timeout 170 node tools/pdf/build.mjs "$OUT"          # 第一遍：目录页码先用 000 占位
python3 tools/pdf/pages.py "$OUT" "$TMP"
timeout 170 node tools/pdf/build.mjs "$OUT" "$TMP"   # 第二遍：填入页码
python3 tools/pdf/pages.py "$OUT" "$TMP.check"
cmp -s "$TMP" "$TMP.check" && echo "页码核对一致" || echo "警告：两遍页码不一致"
ls -lh "$OUT"
