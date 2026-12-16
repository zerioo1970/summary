#!/bin/bash
# 用法：vprog.sh 某个Program.cs  路径1 路径2 ...
# 用指定的 Program.cs 编译启动工作项目，对每个路径打印状态码和 Content-Type，最后恢复原 Program.cs
T=/projects/sandbox/.tools
source $T/env.sh
W=$T/w/WebApiStudy
cp $W/Program.cs $T/Program.cs.bak
cp "$1" $W/Program.cs; shift
cd $W
if ! dotnet build -nologo -v q -clp:ErrorsOnly > $T/build.log 2>&1; then tail -20 $T/build.log; cp $T/Program.cs.bak $W/Program.cs; exit 1; fi
ASPNETCORE_ENVIRONMENT=Development dotnet bin/Debug/net10.0/WebApiStudy.dll --urls http://localhost:5080 > $T/server.log 2>&1 &
PID=$!
for i in $(seq 1 40); do curl -s -o /dev/null http://localhost:5080/ && break; sleep 0.25; done
for p in "$@"; do
  printf '%-28s ' "$p"; curl -s -o /dev/null -w '%{http_code} %{content_type}\n' "http://localhost:5080$p"
done
kill $PID; sleep 0.3
cp $T/Program.cs.bak $W/Program.cs
