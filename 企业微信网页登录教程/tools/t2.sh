. /projects/sandbox/.tools/env.sh
C=/projects/sandbox/summary/企业微信网页登录教程/code
W=/projects/sandbox/.tools/run2; rm -rf $W; mkdir -p $W; cp -r $C/${CH:-ch02}/WeComLogin $W/; cd $W/WeComLogin
sed -i 's/Server=\./Server=127.0.0.1/' appsettings.json
[ -n "$PRE" ] && . "$PRE"
# MOCK=1：用环境变量把企业微信地址和机密换成测试工具的（环境变量优先于 appsettings 和用户机密）
if [ -n "$MOCK" ]; then export WeCom__ApiBase=http://localhost:5090 WeCom__AuthorizeBase=http://localhost:5090 WeCom__CorpId=wwmock0000000001 WeCom__AgentId=1000002 WeCom__Secret=mock-secret-1000002 WeCom__RedirectUri=http://localhost:5080/; fi
dotnet build -v q 2>&1 | grep -E "error|warn" | head
dotnet run --no-build --launch-profile http > /tmp/app.log 2>&1 &
A=$!
for i in $(seq 1 40); do curl -s localhost:5080/ >/dev/null && break; sleep 0.5; done
. ${TESTS:-/projects/sandbox/.tools/tests.sh}
kill $A; wait $A 2>/dev/null; echo "--- app.log"; head -${LOGN:-12} /tmp/app.log
