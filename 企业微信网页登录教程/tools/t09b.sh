. /projects/sandbox/.tools/env.sh
cd /projects/sandbox/.tools/pub/p2; rm -f appsettings.Production.json
dotnet WeComLogin.dll --urls http://localhost:5080 > /tmp/p.log 2>&1 & A=$!
for i in $(seq 1 30); do curl -s localhost:5080/ >/dev/null && break; sleep 0.5; done
cd /projects/sandbox/.tools/pdf && HOME=/projects/sandbox/.tools/home WHO='李四（lisi）' node t08a.mjs
kill $A; wait $A 2>/dev/null; grep "Hosting environment" /tmp/p.log
