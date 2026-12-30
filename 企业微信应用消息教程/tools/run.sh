#!/usr/bin/env bash
# 用法：tools/run.sh <项目目录> [sed 脚本文件] [-- 程序参数...]
#   把项目复制到临时目录，把企业微信地址换成本机模拟接口，启动模拟接口后 dotnet run。
#   REAL=1      不替换地址、不启动模拟接口，直接连真实服务器（实测假 corpid/token 的报错）。
#   sed 脚本    可选，在复制出的 Program.cs 上执行，用来做「改坏一处试试」。
#   PORT        模拟接口端口，默认 18080；几个任务同时跑时各用不同端口。
#   TIMEOUT     dotnet run 的超时秒数，默认 60。
#   SHOWMOCK=1  结束后打印模拟接口收到的请求。
#   KEEP=1      打印临时目录路径（看程序写出的文件）。
#   STDIN       要喂给程序的输入（例如确认删除时输入 y）。
#   PRE         在临时目录里、dotnet run 之前执行的命令（例如复制 Excel 文件）。
#   其余 MOCK_* 环境变量原样传给模拟接口（见 tools/mock/core.py）。
set -u
here=$(cd "$(dirname "$0")" && pwd)
src=$(cd "$1" && pwd); shift
sedf=""
if [ $# -ge 1 ] && [ "$1" != "--" ]; then sedf=$1; shift; fi
[ $# -ge 1 ] && [ "$1" = "--" ] && shift
. /projects/sandbox/.tools/env.sh
port=${PORT:-18080}
work=$(mktemp -d /tmp/wecomrun.XXXX)
cp -r "$src"/. "$work"/
rm -rf "$work/bin" "$work/obj"
if [ "${REAL:-0}" != 1 ]; then
  sed -i "s#https://qyapi.weixin.qq.com/cgi-bin/#http://127.0.0.1:$port/cgi-bin/#g" "$work"/*.cs
fi
[ -n "$sedf" ] && sed -i -f "$sedf" "$work/Program.cs"
if [ "${REAL:-0}" != 1 ]; then
  PYTHONPATH=/projects/sandbox/.tools/pylib MOCK_PORT=$port python3 "$here/mock_wecom.py" 2>"$work/mock.log" &
  mock=$!
  for i in 1 2 3 4 5 6 7 8 9 10; do
    (echo > /dev/tcp/127.0.0.1/$port) 2>/dev/null && break
    sleep 0.3
  done
fi
[ -n "${PRE:-}" ] && (cd "$work" && eval "$PRE")
cd "$work"
if [ -n "${STDIN:-}" ]; then
  printf '%b' "$STDIN" | timeout "${TIMEOUT:-60}" dotnet run -- "$@" 2>&1
else
  timeout "${TIMEOUT:-60}" dotnet run -- "$@" 2>&1 </dev/null
fi
echo "[exit $?]"
[ "${REAL:-0}" != 1 ] && { kill $mock 2>/dev/null; wait $mock 2>/dev/null; }
[ "${SHOWMOCK:-0}" = 1 ] && { echo "--- mock log"; cat "$work/mock.log"; }
[ -n "${KEEP:-}" ] && echo "workdir $work"
exit 0
