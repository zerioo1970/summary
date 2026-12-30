# D:\wecom-py\get_token.py
import requests

import config

# gettoken 是 GET 请求，参数放在网址后面。params 会自动拼成 ?corpid=...&corpsecret=...，
# 并对中文和特殊字符做网址编码，比自己用字符串拼接安全
resp = requests.get(
    config.API + "gettoken",
    params={"corpid": config.CORP_ID, "corpsecret": config.SECRET},
    timeout=10,   # 最多等 10 秒。不写的话，网络不通时程序会一直卡住
)
result = resp.json()   # 把返回的 JSON 文本变成 Python 字典

# 企业微信出错时 HTTP 状态码照样是 200，只能看 errcode：0 才是成功
if result["errcode"] != 0:
    print("取 access_token 失败：", result)
    raise SystemExit(1)   # 退出码 1，让任务计划程序等调用方知道失败了

token = result["access_token"]
# token 相当于临时密码，只显示前 10 位，避免完整地出现在屏幕和日志里
print("取到 access_token：", token[:10] + "……")
print("有效时间（秒）：", result["expires_in"])
