#!/bin/bash
# 检查 Mermaid：bash tools/mm.sh docs/第05章-*.md
export HOME=/projects/sandbox/.tools/home
export PWCORE=$(npm root -g)/@playwright/mcp/node_modules/playwright-core
cd "$(dirname "$0")/.." && for f in "$@"; do echo "== $f"; timeout 120 node tools/mmcheck.mjs "$f"; done
