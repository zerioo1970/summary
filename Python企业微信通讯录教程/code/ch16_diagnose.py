# D:\wecom-contact-py\ch16_diagnose.py
# 按排查顺序检查：网络 → 两个 Secret → 可信 IP 和 Secret 有没有贴反 → 可见范围。只读，不改任何数据
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret
TEST_USERID = "zhangsan"             # 一个确定存在的成员账号，用来试读详情

# 常见错误码的处理提示（全局错误码 + 本书各章）
HINTS = {
    40013: "企业ID不对：到「我的企业 → 企业信息」最下方重新复制（第 3 章）",
    40001: "Secret 不对或被重置了：重新查看并复制（第 3、4 章）",
    41004: "Secret 没填",
    60020: "公网 IP 不在这个 Secret 对应的企业可信IP里：查 from ip 后加进去，等 1 分钟（第 3、4 章）",
    48002: "这个 token 没有调这个接口的权限：Secret 贴反了，或通讯录同步权限是只读（第 2 章）",
    48009: "通讯录同步的 token 不能读详情：APP_SECRET 很可能填成了通讯录同步的 Secret（第 2 章）",
    60111: "成员不存在或不在自建应用的可见范围里：可见范围设成根部门（第 4 章）",
    45009: "调用太频繁：等 1 分钟再试；如果是 Secret 错了多次，IP 可能被禁用一小时（第 6 章）",
}

# 第 1 步：网络和两个 Secret
tokens = {}
for name, secret in [("SYNC_SECRET", SYNC_SECRET), ("APP_SECRET", APP_SECRET)]:
    try:
        r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                         params={"corpid": CORP_ID, "corpsecret": secret}, timeout=10)
    except requests.exceptions.RequestException as e:
        # 只打印异常类型：异常的完整信息里有带 Secret 的网址，不能打印出来
        print(f"× {name} 取 token：网络异常 {type(e).__name__}，检查网络、代理、防火墙（第 5 章）")
        sys.exit(1)
    result = r.json()
    if result["errcode"] == 0:
        tokens[name] = result["access_token"]
        print(f"√ {name} 取 token 成功")
    else:
        print(f"× {name} 取 token 失败 {result['errcode']}：{HINTS.get(result['errcode'], result['errmsg'])}")
if len(tokens) < 2:
    sys.exit(1)

# 第 2 步：sync_token 调 user/list_id（只有通讯录同步 Secret 能调）
body = {"limit": 1}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/list_id",
                  params={"access_token": tokens["SYNC_SECRET"]},
                  data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] == 0:
    print("√ 通讯录同步：能读成员 ID 列表（可信 IP 已配好，Secret 没贴反）")
else:
    print(f"× 通讯录同步调 user/list_id 失败 {result['errcode']}：{HINTS.get(result['errcode'], result['errmsg'])}")

# 第 3 步：app_token 调 user/get（只有自建应用 Secret 能读详情）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": tokens["APP_SECRET"], "userid": TEST_USERID}, timeout=10)
result = r.json()
if result["errcode"] == 0:
    print(f"√ 自建应用：能读 {TEST_USERID} 的详情（{result['name']}）")
else:
    print(f"× 自建应用读 {TEST_USERID} 失败 {result['errcode']}：{HINTS.get(result['errcode'], result['errmsg'])}")
