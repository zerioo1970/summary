# D:\wecom-contact-py\ch06_get_tokens.py
# 用两个 Secret 各取一个 access_token，确认企业 ID 和两个 Secret 都填对了
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID（第 3 章 3.1）
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（第 3 章 3.3）
APP_SECRET = "自建应用的Secret"       # 自建应用「通讯录助手」的 Secret（第 4 章 4.1）

# 1. 用通讯录同步的 Secret 取 token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] == 0:
    sync_token = result["access_token"]
    print(f"通讯录同步：成功，sync_token 前 10 位 {sync_token[:10]}，有效期 {result['expires_in']} 秒")
else:
    print("通讯录同步：失败", result)

# 2. 用自建应用的 Secret 取 token（同一个接口，只是 corpsecret 不同）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] == 0:
    app_token = result["access_token"]
    print(f"自建应用：成功，app_token 前 10 位 {app_token[:10]}，有效期 {result['expires_in']} 秒")
else:
    print("自建应用：失败", result)
