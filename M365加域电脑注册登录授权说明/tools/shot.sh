#!/bin/bash
# 截图：bash tools/shot.sh [前缀...]
export HOME=/projects/sandbox/.tools/home
export PWCORE=$(npm root -g)/@playwright/mcp/node_modules/playwright-core
export CHROME=/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell
cd "$(dirname "$0")/fig" && timeout 170 node shot.mjs "$@"
