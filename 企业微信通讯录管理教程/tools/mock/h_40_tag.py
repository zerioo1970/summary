"""第 32–38 章：标签相关接口。

额外的环境变量：
  MOCK_TAG_NO_NAME=1        tag/get 的 userlist 只返回 userid、不返回 name。模拟「用通讯录同步的 Secret
                            从新 IP 调用」时可能出现的情况：文档 96079 的总述说通讯录同步不再返回 ID 以外的信息，
                            但停用名单里没有 tag/get，真实服务器会不会返回 name 未核实（第 36 章）。
  MOCK_TAG_EMPTY_INVALID=1  addtagusers/deltagusers 成功时也带上空的 "invalidparty": []。
                            依据：真实服务器对这两个接口的出错返回里带着空的 invalidparty（假 token 实测），
                            成功时会不会也带，未核实（第 37 章）。
"""
import os
from core import route, ok, err, STATE, check_token

NO_NAME = os.environ.get("MOCK_TAG_NO_NAME", "") == "1"
EMPTY_INVALID = os.environ.get("MOCK_TAG_EMPTY_INVALID", "") == "1"


def tag_of(v):
    try:
        return STATE["tags"].get(int(v))
    except (TypeError, ValueError):
        return None


@route("POST", "tag/create")
def tag_create(q, body, req):
    b = body or {}
    name = str(b.get("tagname", "")).strip()
    # 全局错误码 90313：40072 标签名为空或超过 32 个字，40071 标签名已存在
    if not name or len(name) > 32:
        return err(40072, "invalid tagname length")
    if any(t["tagname"] == name for t in STATE["tags"].values()):
        return err(40071, "tagname existed")
    tid = b.get("tagid") or (max(STATE["tags"] or [0]) + 1)
    if tid in STATE["tags"]:
        # 指定的 tagid 已被占用时真实服务器返回什么，文档没写（未核实），这里借用 40068
        return err(40068, "invalid tagid")
    STATE["tags"][tid] = {"tagid": tid, "tagname": name, "userlist": [], "partylist": []}
    return {"errcode": 0, "errmsg": "created", "tagid": tid}


@route("POST", "tag/update")
def tag_update(q, body, req):
    b = body or {}
    t = tag_of(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    name = str(b.get("tagname", "")).strip()
    # 全局错误码 90313：40072「不合法的标签名字长度：不允许为空，最大长度限制为32个字」
    if not name or len(name) > 32:
        return err(40072, "invalid tagname length")
    if any(x["tagname"] == name and x["tagid"] != t["tagid"] for x in STATE["tags"].values()):
        return err(40071, "tagname existed")
    t["tagname"] = name
    return {"errcode": 0, "errmsg": "updated"}


@route("GET", "tag/delete")
def tag_delete(q, body, req):
    t = tag_of(q.get("tagid", [""])[0])
    if t is None:
        return err(40068, "invalid tagid")
    del STATE["tags"][t["tagid"]]
    return {"errcode": 0, "errmsg": "deleted"}


@route("GET", "tag/list", need_token=False)
def tag_list(q, body, req):
    # 真实服务器实测：不带 access_token（41001）时返回里带一个空的 taglist；token 不对（40014）时不带
    e = check_token(q)
    if e:
        if e["errcode"] == 41001:
            e["taglist"] = []
        return e
    return ok(taglist=[{"tagid": t["tagid"], "tagname": t["tagname"]} for t in STATE["tags"].values()])


@route("GET", "tag/get")
def tag_get(q, body, req):
    t = tag_of(q.get("tagid", [""])[0])
    if t is None:
        return err(40068, "invalid tagid")          # 90313：标签ID未指定或不存在
    users = [{"userid": u, "name": STATE["users"][u]["name"]} for u in t["userlist"] if u in STATE["users"]]
    if NO_NAME:
        users = [{"userid": u["userid"]} for u in users]
    return ok(tagname=t["tagname"], userlist=users, partylist=list(t["partylist"]))


def _members(b):
    """返回 (userlist, partylist, 错误)。90313 的 40035：两个列表不能同时为空，
    userlist 不超过 1000 个，partylist 不超过 100 个，必须是数组不能是字符串。"""
    ul, pl = b.get("userlist", []), b.get("partylist", [])
    if not isinstance(ul, list) or not isinstance(pl, list):
        return None, None, err(40035, "invalid parameter")
    if not ul and not pl:
        return None, None, err(40035, "invalid parameter")
    if len(ul) > 1000 or len(pl) > 100:
        return None, None, err(40035, "invalid parameter")
    return [str(x).lower() for x in ul], list(pl), None


def _partial(res, bad_u, bad_p):
    """部分无效：invalidlist 是用 | 连起来的字符串，invalidparty 是数组（90214、90215）。"""
    if bad_u:
        res["invalidlist"] = "|".join(bad_u)
    if bad_p or EMPTY_INVALID:
        res["invalidparty"] = bad_p
    return res


@route("POST", "tag/addtagusers")
def tag_add(q, body, req):
    b = body or {}
    t = tag_of(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    users, parties, e = _members(b)
    if e:
        return e
    bad_u = [u for u in users if u not in STATE["users"]]
    bad_p = [p for p in parties if p not in STATE["depts"]]
    if len(bad_u) == len(users) and len(bad_p) == len(parties):
        return err(40070, "all list invalid")   # 90214 返回结果 c)
    if len(set(t["userlist"]) | set(users) - set(bad_u)) + len(set(t["partylist"]) | set(parties) - set(bad_p)) > 30000:
        return err(81003, "tag node count exceed 30000")
    for u in users:
        if u not in bad_u and u not in t["userlist"]:
            t["userlist"].append(u)
    for p in parties:
        if p not in bad_p and p not in t["partylist"]:
            t["partylist"].append(p)
    return _partial(ok(), bad_u, bad_p)


@route("POST", "tag/deltagusers")
def tag_del(q, body, req):
    b = body or {}
    t = tag_of(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    users, parties, e = _members(b)
    if e:
        return e
    # 「非法」按「企业里不存在」处理；存在但本来就不在标签里的，不算非法、直接忽略（真实服务器未核实）
    bad_u = [u for u in users if u not in STATE["users"]]
    bad_p = [p for p in parties if p not in STATE["depts"]]
    if len(bad_u) == len(users) and len(bad_p) == len(parties):
        return err(40031, "all list invalid")   # 90215 返回结果 c)
    t["userlist"] = [u for u in t["userlist"] if u not in users]
    t["partylist"] = [p for p in t["partylist"] if p not in parties]
    return _partial({"errcode": 0, "errmsg": "deleted"}, bad_u, bad_p)
