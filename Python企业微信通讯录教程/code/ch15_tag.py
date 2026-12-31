# D:\wecom-contact-py\ch15_tag.py
# 用 sync_token 建标签「值班人员」，加入张三、李四，再读回来看标签里有谁
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：标签归建它的 Secret 管
TAG_NAME = "值班人员"                 # 标签名
MEMBERS = ["zhangsan", "lisi", "nobody"]     # 要加进标签的人；nobody 是故意写的不存在的账号

# 1. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 建标签，返回 tagid
body = {"tagname": TAG_NAME}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/tag/create",
                  params={"access_token": sync_token},
                  data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("建标签失败：", result)
    sys.exit(1)
tag_id = result["tagid"]
print("建标签成功，tagid =", tag_id)

# 3. 往标签里加人。部分人无效时 errcode 仍是 0，无效的人在 invalidlist 里
body = {"tagid": tag_id, "userlist": MEMBERS}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/tag/addtagusers",
                  params={"access_token": sync_token},
                  data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("加人失败：", result)
    sys.exit(1)
print("加人完成：", result)
if "invalidlist" in result:
    print("这些账号没加进去：", result["invalidlist"])

# 4. 读回来：标签里现在有谁
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/tag/get",
                 params={"access_token": sync_token, "tagid": tag_id}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("读标签失败：", result)
    sys.exit(1)
print(f"标签「{result.get('tagname', TAG_NAME)}」里有：")
for u in result["userlist"]:
    print("  ", u["userid"], u.get("name", ""))
