#!/usr/bin/env bash
# 第 2–4 章用：不写 C#，用 curl 调模拟接口，看「谁收到了」。
# 用法：tools/ch03-curl-mock.sh 请求体.json [请求体2.json ...]
#   先调 gettoken 取 token，再把每个请求体 POST 到 message/send，打印返回 JSON，
#   最后打印模拟接口日志里的 [收到] 等投递行。
#   PORT        模拟接口端口，默认 18001
#   API         要 POST 的接口，默认 message/send
#   SHOWREQ=1   日志里也打印收到的请求行
#   其余 MOCK_* 环境变量（MOCK_VISIBLE、MOCK_BLOCK_IP …）原样传给模拟接口
set -u
here=$(cd "$(dirname "$0")" && pwd)
port=${PORT:-18001}
api=${API:-message/send}
log=$(mktemp /tmp/curlmock.XXXX)
PYTHONPATH=/projects/sandbox/.tools/pylib MOCK_PORT=$port python3 "$here/mock_wecom.py" 2>"$log" &
mock=$!
for i in 1 2 3 4 5 6 7 8 9 10; do
  (echo > /dev/tcp/127.0.0.1/$port) 2>/dev/null && break
  sleep 0.3
done
base="http://127.0.0.1:$port/cgi-bin"
tok=$(curl -s "$base/gettoken?corpid=ww1234567890abcdef&corpsecret=abc")
echo "$tok"
token=$(printf '%s' "$tok" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("access_token",""))')
for f in "$@"; do
  curl -s -X POST -H "Content-Type: application/json" -d "@$f" "$base/$api?access_token=$token"
  echo
done
kill $mock 2>/dev/null; wait $mock 2>/dev/null
echo "--- mock log"
if [ "${SHOWREQ:-0}" = 1 ]; then cat "$log"; else grep -v '^GET \|^POST ' "$log"; fi
rm -f "$log"
