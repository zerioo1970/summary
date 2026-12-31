#!/bin/bash
# 实测本书代码：把 code/*.py 和 code/answers/*.py 复制到临时目录，连模拟接口（或真实服务器）运行一个脚本。
# 用法：tools/run.sh 脚本.py [参数...]
#   REAL=1          连真实服务器 qyapi.weixin.qq.com（代码里是假企业 ID）
#   PRE="a.py b.py" 先静默运行这些脚本（例如先新增王五再修改）
#   BAD='sed 表达式' 改坏复制出来的目标脚本（「改坏一处试试」），可以用 ; 连多条
#   INPUT='yes'     作为键盘输入传给脚本（PRE_INPUT 传给 PRE 里的脚本）
#   CSVEDIT='sed 表达式' 改复制出来的 staff.csv
#   SHOWMOCK=1      运行完显示模拟接口收到的请求（不含 gettoken）
#   SHOWFILE=文件名  运行完显示脚本生成的文件
#   MOCK_*          传给模拟接口，见 tools/mock_wecom.py
set -u
here=$(cd "$(dirname "$0")/.." && pwd)
PY=${PY:-/projects/sandbox/.tools/venv/bin/python}
PORT=${PORT:-18100}
tmp=$(mktemp -d)
cp "$here"/code/*.py "$here"/code/*.csv "$tmp"/ 2>/dev/null; cp "$here"/code/answers/*.py "$tmp"/ 2>/dev/null
script=$1; shift
[ -n "${BAD:-}" ] && sed -i -e "$BAD" "$tmp/$script"
[ -n "${CSVEDIT:-}" ] && sed -i -e "$CSVEDIT" "$tmp/staff.csv"
mock=""
if [ -z "${REAL:-}" ]; then
  sed -i "s#https://qyapi.weixin.qq.com/cgi-bin/#http://127.0.0.1:$PORT/cgi-bin/#g" "$tmp"/*.py
  MOCK_PORT=$PORT "$PY" "$here/tools/mock_wecom.py" 2> "$tmp/mock.log" &
  mock=$!
  for i in $(seq 50); do (echo > /dev/tcp/127.0.0.1/$PORT) 2>/dev/null && break; sleep 0.1; done
fi
cd "$tmp"
for p in ${PRE:-}; do printf '%s\n' "${PRE_INPUT:-}" | "$PY" "$p" > /dev/null; done
n0=$(cat mock.log 2>/dev/null | wc -l)
printf '%s\n' "${INPUT:-}" | PYTHONIOENCODING=utf-8 timeout 60 "$PY" "$script" "$@"
echo "[退出码 $?]"
[ -n "${SHOWFILE:-}" ] && { echo "---- $SHOWFILE ----"; cat "$SHOWFILE"; }
if [ -n "$mock" ]; then
  kill $mock 2>/dev/null
  [ -n "${SHOWMOCK:-}" ] && { echo "---- 模拟接口收到的请求 ----"; tail -n +$((n0+1)) mock.log | grep -av '^GET gettoken'; }
fi
rm -rf "$tmp"
