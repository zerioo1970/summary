#!/bin/bash
# 只在回环高端口启动临时 HTTP 服务，复现“端口写错导致 refused”。
set -euo pipefail

work=$(mktemp -d /tmp/ch80-net.XXXXXX)
pid=
cleanup() {
    if [[ -n $pid ]]; then
        kill "$pid" 2>/dev/null || true
        wait "$pid" 2>/dev/null || true
    fi
    rm -rf -- "$work"
}
trap cleanup EXIT

printf 'network-ok\n' >"$work/index.html"
python3 -m http.server 18080 --bind 127.0.0.1 \
    --directory "$work" >"$work/server.log" 2>&1 &
pid=$!
sleep 1

printf '%s\n' '--- 错误端口 18081，预期 refused ---'
curl --connect-timeout 2 -sS http://127.0.0.1:18081/ || true
printf '%s\n' '--- 实际监听 ---'
ss -ltnp 'sport = :18080'
printf '%s\n' '--- 正确端口 18080 ---'
curl -fsS http://127.0.0.1:18080/
