# D:\wecom-contact-py\ch06_ex1.py（第 6 章练习的参考答案）
# 取 sync_token，失败时按 errcode 打印中文提示
import requests

CORP_ID = "ww1234567890abcdef"
SYNC_SECRET = "通讯录同步的Secret"

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
code = result["errcode"]
if code == 0:
    print("成功：企业ID和 Secret 都对")
elif code == 40013:
    print("企业ID不对：到「我的企业 → 企业信息」页面最下方重新复制")
elif code == 40001:
    print("Secret 不对：重新复制，注意前后不要带空格；管理员重置过 Secret 的话要用新的")
elif code == 41004:
    print("Secret 是空的：SYNC_SECRET 那一行没填")
else:
    print("其他错误：", result)
