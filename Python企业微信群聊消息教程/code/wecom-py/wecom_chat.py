# D:\wecom-py\wecom_chat.py
# 命令行发消息的小工具（第 11 章）。用法（在 D:\wecom-py 里运行）：
#   python wecom_chat.py "要发的文字"
#   python wecom_chat.py --md "**markdown** 内容"
import json
import sys

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）
CHAT_ID = "ops2026"              # 第 6 章建的群的 ID

# ① 读命令行参数。sys.argv[0] 是脚本名，后面才是你输入的内容
args = sys.argv[1:]
if len(args) == 1 and args[0] != "--md":
    msgtype = "text"
    content = args[0]
elif len(args) == 2 and args[0] == "--md":
    msgtype = "markdown"
    content = args[1]
else:
    print('用法：python wecom_chat.py "要发的文字"')
    print('  或：python wecom_chat.py --md "**markdown** 内容"')
    raise SystemExit(2)
# 命令行里打的 \n 是两个普通字符（反斜杠和 n），换成真正的换行
content = content.replace("\\n", "\n")

try:
    # ② 取 access_token（第 5 章）
    r = requests.get(
        "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
        params={"corpid": CORP_ID, "corpsecret": SECRET},
        timeout=10,
    ).json()
    if r["errcode"] != 0:
        print("取 access_token 失败：", r)
        raise SystemExit(1)

    # ③ 发消息：text 和 markdown 的内容字段都叫 content，只是外层名字不同（第 7、8 章）
    body = {"chatid": CHAT_ID, "msgtype": msgtype, msgtype: {"content": content}}
    result = requests.post(
        "https://qyapi.weixin.qq.com/cgi-bin/appchat/send",
        params={"access_token": r["access_token"]},
        data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
        headers={"Content-Type": "application/json; charset=utf-8"},
        timeout=10,
    ).json()
except requests.RequestException as e:
    # 网络错误（连不上、超时）时根本没有 errcode。
    # 只打印错误类型：完整的错误信息里带着网址，网址里有 Secret 或 access_token
    print("网络错误：", type(e).__name__)
    raise SystemExit(1)

if result["errcode"] != 0:
    print("发送失败：", result)
    raise SystemExit(1)
print("已发送到群", CHAT_ID)
