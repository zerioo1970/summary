. /projects/sandbox/.tools/env.sh
W=/projects/sandbox/.tools/pub/p2; cd $W
sed -i 's/Server=\./Server=127.0.0.1/' appsettings.json
run(){ dotnet WeComLogin.dll --urls http://localhost:5080 > /tmp/p.log 2>&1 & A=$!; for i in $(seq 1 30); do curl -s localhost:5080/ >/dev/null && break; kill -0 $A 2>/dev/null || break; sleep 0.5; done; "$@"; kill $A 2>/dev/null; wait $A 2>/dev/null; echo "--- 控制台"; grep -v "^\s*at " /tmp/p.log | head -14; }
t(){ for u in /api/dev/token /api/employees/zhangsan /api/auth-url "/api/me?code=x"; do echo "GET $u → $(curl -s -w ' [%{http_code}]' localhost:5080$u)"; done; }
echo "######## A 没有 Production 文件"; rm -f appsettings.Production.json; run t
echo "######## B 有 Production 文件"; cp /projects/sandbox/summary/企业微信网页登录教程/code/ch09/server/appsettings.Production.json .; run t
echo "######## C Production 文件少一个逗号"; sed -i 's/"https:\/\/qyapi.weixin.qq.com",/"https:\/\/qyapi.weixin.qq.com"/' appsettings.Production.json; run t
