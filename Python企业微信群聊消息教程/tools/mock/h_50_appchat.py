"""群聊会话接口 appchat/create、update、get、send 的模拟。

格式和限制按官方文档（2026-12 核对）：
  创建群聊会话 90245、修改群聊会话 98913、获取群聊会话 98914、应用推送消息 90248、全局错误码 90313。
错误码取自全局错误码 90313 的 86xxx 一段。真实服务器在某种情况下具体返回哪一个，
需要真实企业才能验证，正文里标「⚠ 未实测」。

模拟接口启动时已有的群（每次启动都一样，第 11 章起的程序用它们）：
  proj2026   2026年超声项目群，群主 zhangsan，成员 zhangsan、lisi、wangwu（本应用建的）
  notice01   销售部通知群，群主 wangwu，成员 wangwu、zhaoliu、sunqi（本应用建的）
  other001   别的应用建的群，本应用调 get/update/send 时返回 86008

环境变量：
  MOCK_NOT_ROOT=1  模拟「应用可见范围不是根部门」，appchat/* 全部返回 48002（⚠ 真实错误码未实测）
"""
import os, re
from core import route, ok, err, STATE

APP = "1000002"          # 本应用的 AgentId（示例值）
CHATS0 = {
    "proj2026": {"chatid": "proj2026", "name": "2026年超声项目群", "owner": "zhangsan",
                 "userlist": ["zhangsan", "lisi", "wangwu"], "chat_type": 0, "app": APP},
    "notice01": {"chatid": "notice01", "name": "销售部通知群", "owner": "wangwu",
                 "userlist": ["wangwu", "zhaoliu", "sunqi"], "chat_type": 0, "app": APP},
    "other001": {"chatid": "other001", "name": "别的应用建的群", "owner": "sunqi",
                 "userlist": ["sunqi", "zhangsan"], "chat_type": 0, "app": "1000009"},
}
STATE["extra"]["chats"] = {k: dict(v, userlist=list(v["userlist"])) for k, v in CHATS0.items()}
STATE["extra"]["auto_seq"] = 0
STATE["extra"]["sent"] = []
NOT_ROOT = os.environ.get("MOCK_NOT_ROOT") == "1"


def chats():
    return STATE["extra"]["chats"]


def _cut50(name):
    return name[:50]           # 文档：最多 50 个 utf8 字符，超过将截断


def _bad_users(ids):
    return [u for u in ids if u not in STATE["users"]]


def _own(chatid):
    """检查 chatid 存在且是本应用建的。返回 (群, 错误)。"""
    if not chatid:
        return None, err(86201, "chatid required")
    c = chats().get(chatid)
    if c is None:
        return None, err(86003, "chatid not exist")
    if c["app"] != APP:
        return None, err(86008, "not allowed to operate chat created by other app")
    return c, None


@route("POST", "appchat/create")
def create(q, body, req):
    if NOT_ROOT:
        return err(48002, "api forbidden")
    if body is None:
        return err(47001, "data format error")
    users = body.get("userlist") or []
    if not isinstance(users, list) or len(users) == 0:
        return err(86204, "userlist required")
    users = list(dict.fromkeys(users))             # 重复的账号只算一次
    if len(users) < 2 or len(users) > 2000:
        return err(86006, "invalid chat member count")
    if _bad_users(users):
        return err(86007, "invalid chat member")
    owner = body.get("owner")
    if owner is not None and owner not in users:
        return err(86207, "chat owner not in userlist")
    if owner is None:
        owner = users[0]          # 文档：不指定时随机选一人。模拟接口固定选第一个，方便对照
    chatid = body.get("chatid")
    if chatid is not None:
        if not isinstance(chatid, str) or chatid == "":
            return err(86001, "invalid chatid")
        if len(chatid) > 32:
            return err(86205, "chatid too long")
        if not re.fullmatch(r"[0-9a-zA-Z]+", chatid):
            return err(86001, "invalid chatid")
        if chatid in chats():
            return err(86215, "chatid already exists")
    else:
        STATE["extra"]["auto_seq"] += 1
        chatid = "wrMockChat%06d" % STATE["extra"]["auto_seq"]
    name = body.get("name")
    name = _cut50(name) if isinstance(name, str) else ""
    chats()[chatid] = {"chatid": chatid, "name": name, "owner": owner, "userlist": users,
                       "chat_type": 0, "app": APP}
    return ok(chatid=chatid)


@route("GET", "appchat/get")
def get(q, body, req):
    if NOT_ROOT:
        return err(48002, "api forbidden")
    c, e = _own(q.get("chatid", [""])[0])
    if e:
        return e
    info = {k: c[k] for k in ("chatid", "name", "owner", "userlist", "chat_type")}
    return ok(chat_info=info)


@route("POST", "appchat/update")
def update(q, body, req):
    if NOT_ROOT:
        return err(48002, "api forbidden")
    if body is None:
        return err(47001, "data format error")
    c, e = _own(body.get("chatid"))
    if e:
        return e
    add = body.get("add_user_list") or []
    dele = body.get("del_user_list") or []
    if _bad_users(add) or _bad_users(dele):
        return err(86007, "invalid chat member")
    new_owner = body.get("owner", c["owner"])
    if c["owner"] in dele and "owner" not in body:
        return err(86005, "invalid chat owner")     # 文档：del_user_list 包含群主时 owner 必填
    users = [u for u in c["userlist"] if u not in dele]
    for u in add:
        if u not in users:
            users.append(u)
    if len(users) > 2000:
        return err(86006, "invalid chat member count")
    if new_owner not in users:
        return err(86005, "invalid chat owner")
    if "name" in body and isinstance(body["name"], str):
        c["name"] = _cut50(body["name"])
    c["owner"] = new_owner
    c["userlist"] = users
    return ok()


TYPES = {"text", "image", "voice", "video", "file", "textcard", "news", "mpnews", "markdown"}


@route("POST", "appchat/send")
def send(q, body, req):
    if NOT_ROOT:
        return err(48002, "api forbidden")
    if body is None:
        return err(47001, "data format error")
    c, e = _own(body.get("chatid"))
    if e:
        return e
    t = body.get("msgtype")
    if t not in TYPES:
        return err(40008, "invalid message type")
    part = body.get(t)
    if not isinstance(part, dict):
        return err(40035, "invalid parameter")
    if t in ("text", "markdown"):
        content = part.get("content") or ""
        if content == "":
            return err(44004, "empty content")
        if len(content.encode("utf-8")) > 2048:
            return err(45002, "content size out of limit")
    if t in ("image", "voice", "video", "file"):
        media = STATE["extra"].get("media", {})
        if part.get("media_id") not in media:
            return err(40007, "invalid media_id")
    if t in ("textcard",):
        for k in ("title", "description", "url"):
            if not part.get(k):
                return err(40035, "invalid parameter")
    if t in ("news", "mpnews"):
        arts = part.get("articles") or []
        if len(arts) > 8:
            return err(45008, "article size out of limit")   # 全局错误码 90313：图文最多 8 条
        if len(arts) == 0:
            return err(40035, "invalid parameter")           # 文档没写 0 条返回什么，模拟接口用 40035
    STATE["extra"]["sent"].append(body)
    return ok()
