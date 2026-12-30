# D:\wecom-py\ch05_token_expire.py（第 5 章练习答案）
import datetime

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）

result = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("取 access_token 失败：", result)
    raise SystemExit(1)

seconds = result["expires_in"]   # 秒数，正常是 7200
expire_at = datetime.datetime.now() + datetime.timedelta(seconds=seconds)
print(f"有效 {seconds // 60} 分钟，大约 {expire_at:%H:%M} 过期")
