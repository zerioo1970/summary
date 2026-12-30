# D:\wecom-py\wecom_chat.py
"""往企业微信自建群发消息。

命令行用法（在 D:\\wecom-py 里运行）：
  python wecom_chat.py "要发的文字"
  python wecom_chat.py --md "**markdown** 内容"

在别的 Python 程序里用：
  from wecom_chat import get_token, send_text
  send_text(get_token(), "ops2026", "内容")
"""
import json
import sys

import requests

import config


def get_token():
    """用企业 ID 和 Secret 换 access_token（第 5 章）。"""
    r = requests.get(
        config.API + "gettoken",
        params={"corpid": config.CORP_ID, "corpsecret": config.SECRET},
        timeout=10,
    ).json()
    if r["errcode"] != 0:
        raise RuntimeError(f"取 access_token 失败：{r}")
    return r["access_token"]


def post(token, path, body):
    """POST 一个 JSON 请求体，errcode 不是 0 就报错（第 6 章）。"""
    result = requests.post(
        config.API + path,
        params={"access_token": token},
        data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
        headers={"Content-Type": "application/json; charset=utf-8"},
        timeout=10,
    ).json()
    if result["errcode"] != 0:
        raise RuntimeError(f"调用 {path} 失败：{result}")
    return result


def create_chat(token, name, owner, userlist, chatid):
    """建群，返回 chatid（第 6 章）。"""
    body = {"name": name, "owner": owner, "userlist": userlist, "chatid": chatid}
    return post(token, "appchat/create", body)["chatid"]


def send_text(token, chatid, content, mentioned_list=None):
    """发文本消息（第 7 章）。mentioned_list 例如 ["zhangsan"] 或 ["@all"]。"""
    text = {"content": content}
    if mentioned_list:
        text["mentioned_list"] = mentioned_list
    post(token, "appchat/send", {"chatid": chatid, "msgtype": "text", "text": text})


def send_markdown(token, chatid, content):
    """发 markdown 消息（第 8 章）。"""
    post(token, "appchat/send", {"chatid": chatid, "msgtype": "markdown", "markdown": {"content": content}})


if __name__ == "__main__":
    args = sys.argv[1:]
    if not args or (args[0] == "--md" and len(args) < 2):
        print(__doc__)
        raise SystemExit(2)

    # 命令行里打的 \n 是两个普通字符（反斜杠和 n），这里换成真正的换行
    is_md = args[0] == "--md"
    content = (args[1] if is_md else args[0]).replace("\\n", "\n")
    try:
        token = get_token()
        if is_md:
            send_markdown(token, config.CHAT_ID, content)
        else:
            send_text(token, config.CHAT_ID, content)
    except RuntimeError as e:
        print("发送失败：", e)
        raise SystemExit(1)
    except requests.RequestException as e:
        # 网络层面的错误（连不上、超时），这时根本没有 errcode。
        # 只打印错误类型：完整的错误信息里带着网址，网址里有 Secret 或 access_token
        print("网络错误：", type(e).__name__)
        raise SystemExit(1)
    print("已发送到群", config.CHAT_ID)
