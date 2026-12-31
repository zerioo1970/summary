# D:\wecom-contact-py\ch05_check.py
# 检查 Python、requests 和网络：能连上企业微信服务器，并显示企业微信看到的公网 IP
import sys
import requests

print("Python 版本：", sys.version.split()[0])
print("requests 版本：", requests.__version__)

# 不带参数调 gettoken，一定返回错误，但错误信息里有 from ip（企业微信看到的公网 IP）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken", timeout=10)
result = r.json()
print("HTTP 状态码：", r.status_code)
print("企业微信的回答：", result)
print("你的公网 IP：", result["errmsg"].split("from ip: ")[1].split(",")[0])
