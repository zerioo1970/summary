# 用法：tm.sh 测试脚本 —— 启动模拟企业微信(5090)，再用 t2.sh 启动 WeComLogin(5080) 并执行测试
. /projects/sandbox/.tools/env.sh
M=/projects/sandbox/.tools/runm; rm -rf $M; mkdir -p $M; cp -r /projects/sandbox/summary/企业微信网页登录教程/tools/mock/WeComMock $M/; cd $M/WeComMock
[ -n "$MPRE" ] && . "$MPRE"
dotnet build -v q 2>&1 | grep -E " error |warn" | head
dotnet run --no-build --launch-profile http > /tmp/mock.log 2>&1 &
MP=$!
for i in $(seq 1 40); do curl -s localhost:5090/ >/dev/null && break; sleep 0.5; done
if [ -n "$NOSITE" ]; then cd /projects/sandbox/.tools; bash "$1"; else TESTS="$1" bash /projects/sandbox/.tools/t2.sh; fi
kill $MP; wait $MP 2>/dev/null
echo "--- mock.log"; grep -v "^      Content root\|Hosting environment\|Press Ctrl\|Lifetime\[0\]$" /tmp/mock.log | head -${MLOGN:-40}
