#!/usr/bin/env bash
# 用法：tools/run.sh <项目目录> [补丁脚本]
#   默认把项目复制到临时目录，把企业微信地址换成本机模拟接口，启动模拟接口后 dotnet run。
#   REAL=1：不替换地址，直接连真实服务器（用于实测假 corpid/token 的报错）。
#   补丁脚本（可选）：在复制出的 Program.cs 上执行的 sed 表达式文件，用来做「改坏一处试试」。
#   TIMEOUT：dotnet run 的超时秒数，默认 60。
set -u
here=$(cd "$(dirname "$0")" && pwd)
src=$(cd "$1" && pwd)
. /projects/sandbox/.tools/env.sh
work=$(mktemp -d /tmp/wecomrun.XXXX)
cp -r "$src"/. "$work"/
rm -rf "$work/bin" "$work/obj"
if [ "${REAL:-0}" != 1 ]; then
  sed -i 's#https://qyapi.weixin.qq.com/cgi-bin/#http://127.0.0.1:18080/cgi-bin/#' "$work/Program.cs"
fi
[ $# -ge 2 ] && sed -i -f "$2" "$work/Program.cs"
if [ "${REAL:-0}" != 1 ]; then
  python3 "$here/mock_wecom.py" 18080 2>"$work/mock.log" &
  mock=$!
  sleep 1
fi
cd "$work" && timeout "${TIMEOUT:-60}" dotnet run 2>&1
echo "[exit $?]"
[ "${REAL:-0}" != 1 ] && kill $mock
[ "${SHOWMOCK:-0}" = 1 ] && { echo "--- mock log"; cat "$work/mock.log"; }
[ -n "${KEEP:-}" ] && echo "workdir $work"
exit 0
