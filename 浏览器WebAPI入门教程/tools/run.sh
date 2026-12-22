#!/bin/bash
# 用法：run.sh NN test.mjs [额外 --urls]
# 把 code/chNN 复制进工作项目 w/WebApiStudy，编译，启动网站，运行测试脚本，然后停止网站
set -u
T=/projects/sandbox/.tools
source $T/env.sh
NN=$1; TEST=$2
R=/projects/sandbox/summary/浏览器WebAPI入门教程
W=$T/w/WebApiStudy
mkdir -p $W
[ -z "${NOCOPY:-}" ] && cp -r $R/code/ch$NN/. $W/
cd $W
if ! dotnet build -nologo -v q -clp:ErrorsOnly > $T/build.log 2>&1; then cat $T/build.log | tail -20; exit 1; fi
ASPNETCORE_ENVIRONMENT=Development dotnet bin/Debug/net10.0/WebApiStudy.dll --urls "${URLS:-http://localhost:5080}" > $T/server.log 2>&1 &
PID=$!
for i in $(seq 1 40); do curl -s -o /dev/null http://localhost:5080/ && break; sleep 0.25; done
cd $T
HOME=$T/home timeout 150 node $TEST
RC=$?
kill $PID 2>/dev/null; sleep 0.3
exit $RC
