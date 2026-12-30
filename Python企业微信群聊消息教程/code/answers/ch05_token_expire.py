# D:\wecom-py\ch05_token_expire.py（第 5 章练习答案）
import datetime

import requests

import config

result = requests.get(
    config.API + "gettoken",
    params={"corpid": config.CORP_ID, "corpsecret": config.SECRET},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("取 access_token 失败：", result)
    raise SystemExit(1)

seconds = result["expires_in"]   # 秒数，正常是 7200
expire_at = datetime.datetime.now() + datetime.timedelta(seconds=seconds)
print(f"有效 {seconds // 60} 分钟，大约 {expire_at:%H:%M} 过期")
