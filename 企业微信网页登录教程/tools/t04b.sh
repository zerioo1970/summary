echo "== 不编码"; curl -s -i "localhost:5090/mock/pick?who=zhangsan&redirect_uri=http://localhost:5080/?a=1&b=2&state=x" | grep -i "^location"
curl -s "localhost:5090/connect/oauth2/authorize?appid=wwmock0000000001&redirect_uri=http://localhost:5080/?a=1&b=2&state=x" | grep -o "完成后跳回：[^<]*"
T=$(curl -s "localhost:5090/cgi-bin/gettoken?corpid=wwmock0000000001&corpsecret=mock-secret-1000002" | python3 -c "import json,sys;print(json.load(sys.stdin)['access_token'])")
C=$(curl -s -i "localhost:5090/mock/pick?who=zhangsan&redirect_uri=http%3A%2F%2Flocalhost%3A5080%2F&state=x" | grep -i "^location" | grep -o "MOCKCODE[0-9a-f]*")
echo "== TryGetValue 两次"; for i in 1 2; do curl -s "localhost:5090/cgi-bin/auth/getuserinfo?access_token=$T&code=$C"; echo; done
echo "== 端口占用"; cd /projects/sandbox/.tools/runm/WeComMock && timeout 15 dotnet run --no-build --launch-profile http 2>&1 | grep -i -E "fail|bind|address|error" | head -5
