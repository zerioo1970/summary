"""第 32–38 章：标签相关接口。"""
from core import route, ok, err, STATE, check_token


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
        return err(40068, "invalid tagid")
    users = [{"userid": u, "name": STATE["users"][u]["name"]} for u in t["userlist"] if u in STATE["users"]]
    return ok(tagname=t["tagname"], userlist=users, partylist=list(t["partylist"]))


def _members(b):
    return [str(x).lower() for x in b.get("userlist", [])], list(b.get("partylist", []))


@route("POST", "tag/addtagusers")
def tag_add(q, body, req):
    b = body or {}
    t = tag_of(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    users, parties = _members(b)
    if not users and not parties:
        return err(40031, "invalid user list")
    if len(users) > 1000 or len(parties) > 100:
        return err(60117, "too many members")
    bad_u = [u for u in users if u not in STATE["users"]]
    bad_p = [p for p in parties if p not in STATE["depts"]]
    for u in users:
        if u not in bad_u and u not in t["userlist"]:
            t["userlist"].append(u)
    for p in parties:
        if p not in bad_p and p not in t["partylist"]:
            t["partylist"].append(p)
    res = ok()
    if bad_u and len(bad_u) == len(users) and not parties:
        return err(40031, "invalid user list")
    if bad_u:
        res["invalidlist"] = "|".join(bad_u)
    if bad_p:
        res["invalidparty"] = bad_p
    return res


@route("POST", "tag/deltagusers")
def tag_del(q, body, req):
    b = body or {}
    t = tag_of(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    users, parties = _members(b)
    if not users and not parties:
        return err(40031, "invalid user list")
    bad_u = [u for u in users if u not in t["userlist"]]
    bad_p = [p for p in parties if p not in t["partylist"]]
    t["userlist"] = [u for u in t["userlist"] if u not in users]
    t["partylist"] = [p for p in t["partylist"] if p not in parties]
    res = {"errcode": 0, "errmsg": "deleted"}
    if bad_u:
        res["invalidlist"] = "|".join(bad_u)
    if bad_p:
        res["invalidparty"] = bad_p
    return res
