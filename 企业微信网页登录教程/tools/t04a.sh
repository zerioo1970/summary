curl -s "localhost:5090/connect/oauth2/authorize?appid=wwmock0000000001&redirect_uri=http%3A%2F%2Flocalhost%3A5080%2F&state=x" | grep -o "赵六（zhaoliu）"
T=$(curl -s "localhost:5090/cgi-bin/gettoken?corpid=wwmock0000000001&corpsecret=mock-secret-1000002" | python3 -c "import json,sys;print(json.load(sys.stdin)['access_token'])")
curl -s "localhost:5090/cgi-bin/user/get?access_token=$T&userid=zhaoliu"; echo
for i in 3 4; do curl -s "localhost:5090/cgi-bin/department/get?access_token=$T&id=$i"; echo; done
