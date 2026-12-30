#!/bin/bash
# 实测教程代码：把 code/wecom-py 复制到临时目录，连模拟接口（或真实服务器）运行一个脚本。
# 用法：tools/run.sh 脚本.py [参数...]
#   REAL=1      连真实服务器 qyapi.weixin.qq.com（config.py 不改，假企业 ID 会得到 40013）
#   SHOWMOCK=1  运行完显示模拟接口收到的请求
#   PRE="a.py b.py"  先静默运行这些脚本（例如先建群再发消息）
#   BAD=文件.sed     用 sed 脚本改坏复制出来的目标脚本（"改坏一处试试"）
#   CFG=文件.sed     用 sed 脚本改复制出来的 config.py
#   PORT        模拟接口端口，默认 18090
#   PY          Python 解释器，默认 /projects/sandbox/.tools/venv/bin/python
set -u
here=$(cd "$(dirname "$0")/.." && pwd)
PY=${PY:-/projects/sandbox/.tools/venv/bin/python}
PORT=${PORT:-18090}
tmp=$(mktemp -d)
cp "$here"/code/wecom-py/* "$here"/code/answers/* "$tmp"/
cp "$here"/tools/chart.png "$here"/tools/report.xlsx "$tmp"/
script=$1; shift
[ -n "${BAD:-}" ] && sed -i -f "$here/$BAD" "$tmp/$script"
[ -n "${CFG:-}" ] && sed -i -f "$here/$CFG" "$tmp/config.py"
mock=""
if [ -z "${REAL:-}" ]; then
  sed -i "s#^API = .*#API = \"http://127.0.0.1:$PORT/cgi-bin/\"#" "$tmp/config.py"
  MOCK_PORT=$PORT "$PY" "$here/tools/mock_wecom.py" 2> "$tmp/mock.log" &
  mock=$!
  for i in $(seq 50); do (echo > /dev/tcp/127.0.0.1/$PORT) 2>/dev/null && break; sleep 0.1; done
fi
cd "$tmp"
for p in ${PRE:-}; do "$PY" "$p" > /dev/null; done
n0=$(cat mock.log 2>/dev/null | wc -l)
timeout 60 "$PY" "$script" "$@"
echo "[退出码 $?]"
if [ -n "$mock" ]; then
  kill $mock 2>/dev/null
  [ -n "${SHOWMOCK:-}" ] && { echo "---- 模拟接口收到的请求 ----"; tail -n +$((n0+1)) mock.log | grep -av '^GET /cgi-bin/gettoken'; }
fi
rm -rf "$tmp"
