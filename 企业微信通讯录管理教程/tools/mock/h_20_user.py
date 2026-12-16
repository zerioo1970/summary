"""第 14–24 章：成员相关接口。"""
import copy
from core import route, ok, err, STATE, FAIL_USERS

# user/get 返回的字段（内部用的 enable 不返回，用 status 表示：1 已激活 2 已禁用 4 未激活 5 退出企业）
HIDDEN = {"enable"}


def user_out(u):
    d = {k: v for k, v in u.items() if k not in HIDDEN}
    return d


def set_membership(userid, depts):
    m = [x for x in STATE["membership"] if x[0] != userid]
    m += [(userid, d) for d in depts]
    STATE["membership"] = m


def mobile_owner(mobile):
    for u in STATE["users"].values():
        if mobile and u["mobile"] == mobile:
            return u["userid"]
    return None


def email_owner(email):
    for u in STATE["users"].values():
        if email and (u["email"] == email or u["biz_mail"] == email):
            return u["userid"]
    return None


@route("GET", "user/get")
def user_get(q, body, req):
    uid = q.get("userid", [""])[0]
    if not uid:
        return err(41009, "missing userid")
    u = STATE["users"].get(uid.lower())
    if u is None or uid in FAIL_USERS:
        return err(60111, "userid not found")
    return ok(**user_out(u))


@route("POST", "user/create")
def user_create(q, body, req):
    b = body or {}
    uid = str(b.get("userid", "")).strip()
    name = str(b.get("name", "")).strip()
    if not uid:
        return err(41009, "missing userid")
    if not name:
        return err(41013, "missing name")
    if uid.lower() in STATE["users"]:
        return err(60102, "userid existed")
    mobile = str(b.get("mobile", ""))
    email = str(b.get("email", ""))
    if mobile and mobile_owner(mobile):
        return err(60104, "mobile existed")
    if email and email_owner(email):
        return err(60106, "email existed")
    depts = b.get("department") or [1]
    for d in depts:
        if d not in STATE["depts"]:
            return err(60003, "department not found")
    u = {"userid": uid, "name": name, "department": list(depts), "order": b.get("order") or [0] * len(depts),
         "position": b.get("position", ""), "mobile": mobile, "gender": str(b.get("gender", "0")),
         "email": email, "biz_mail": "", "is_leader_in_dept": b.get("is_leader_in_dept") or [0] * len(depts),
         "direct_leader": b.get("direct_leader", []), "avatar": "", "thumb_avatar": "", "telephone": b.get("telephone", ""),
         "alias": b.get("alias", ""), "address": b.get("address", ""), "open_userid": "",
         "main_department": b.get("main_department", depts[0]), "status": 4, "enable": int(b.get("enable", 1)),
         "extattr": {"attrs": []}, "external_position": "", "qr_code": ""}
    if u["enable"] == 0:
        u["status"] = 2
    STATE["users"][uid.lower()] = u
    set_membership(uid.lower(), depts)
    return {"errcode": 0, "errmsg": "created"}


@route("POST", "user/update")
def user_update(q, body, req):
    b = body or {}
    uid = str(b.get("userid", "")).lower()
    if not uid:
        return err(41009, "missing userid")
    u = STATE["users"].get(uid)
    if u is None:
        return err(60111, "userid not found")
    if "mobile" in b and b["mobile"] != u["mobile"]:
        owner = mobile_owner(b["mobile"])
        if owner and owner != uid:
            return err(60104, "mobile existed")
    if "department" in b:
        for d in b["department"]:
            if d not in STATE["depts"]:
                return err(60003, "department not found")
    for k in ("name", "position", "gender", "email", "telephone", "alias", "address", "direct_leader", "main_department"):
        if k in b:
            u[k] = b[k]
    # 已激活的成员，手机号要本人修改：参数被忽略，但不报错（官方文档的说法）
    if "mobile" in b and u["status"] not in (1,):
        u["mobile"] = b["mobile"]
    if "department" in b:
        u["department"] = list(b["department"])
        u["order"] = b.get("order") or [0] * len(u["department"])
        u["is_leader_in_dept"] = b.get("is_leader_in_dept") or [0] * len(u["department"])
        if u["main_department"] not in u["department"]:
            u["main_department"] = u["department"][0]
        set_membership(uid, u["department"])
    if "enable" in b:
        u["enable"] = int(b["enable"])
        if u["enable"] == 0:
            u["status"] = 2
        elif u["status"] == 2:
            u["status"] = 1
    return {"errcode": 0, "errmsg": "updated"}


def remove_user(uid):
    STATE["users"].pop(uid, None)
    STATE["membership"] = [x for x in STATE["membership"] if x[0] != uid]
    for t in STATE["tags"].values():
        if uid in t["userlist"]:
            t["userlist"].remove(uid)


@route("GET", "user/delete")
def user_delete(q, body, req):
    uid = q.get("userid", [""])[0].lower()
    if not uid:
        return err(41009, "missing userid")
    if uid not in STATE["users"]:
        return err(60111, "userid not found")
    remove_user(uid)
    return {"errcode": 0, "errmsg": "deleted"}


@route("POST", "user/batchdelete")
def user_batchdelete(q, body, req):
    ids = [str(x).lower() for x in (body or {}).get("useridlist", [])]
    if not ids:
        return err(41009, "missing userid")
    if len(ids) > 200:
        return err(60135, "useridlist size exceed 200")
    for i in ids:
        if i not in STATE["users"]:
            return err(60111, "userid not found")
    for i in ids:
        remove_user(i)
    return {"errcode": 0, "errmsg": "deleted"}


@route("POST", "user/getuserid")
def user_getuserid(q, body, req):
    mobile = str((body or {}).get("mobile", ""))
    if not mobile:
        return err(40066, "missing mobile")
    owner = mobile_owner(mobile)
    if not owner:
        return err(46004, "user no exist")
    return ok(userid=owner)


@route("POST", "user/get_userid_by_email")
def user_by_email(q, body, req):
    email = str((body or {}).get("email", ""))
    if not email:
        return err(40066, "missing email")
    owner = email_owner(email)
    if not owner:
        return err(46004, "user no exist")
    return ok(userid=owner)


@route("POST", "batch/invite")
def batch_invite(q, body, req):
    # 官方文档 90975：user 最多 1000 个，party、tag 各最多 100 个；三者不能同时为空；
    # 部分无效时邀请照常执行，返回无效的部分。真实服务器连报错时也带这三个空数组（实测 41001），所以总是返回。
    # 三者都为空、超过数量上限时真实的错误码文档没写，这里的 40031 是模拟接口自定的。
    b = body or {}
    users, parties, tags = b.get("user", []), b.get("party", []), b.get("tag", [])
    if not users and not parties and not tags:
        return err(40031, "invalid user list")
    bad_u = [x for x in users if str(x).lower() not in STATE["users"]]
    bad_p = [x for x in parties if x not in STATE["depts"]]
    bad_t = [x for x in tags if x not in STATE["tags"]]
    # 邀请只是发通知，成员自己登录企业微信后 status 才会从 4 变成 1，所以这里不改 status
    return ok(invaliduser=bad_u, invalidparty=bad_p, invalidtag=bad_t)


# corp/get_join_qrcode（第 23 章）在 h_23_qrcode.py


@route("POST", "user/get_active_stat")
def active_stat(q, body, req):
    # 官方文档 92714（2022 年存档，现在的文档目录里已经没有这一篇）：date 必填，最长支持获取 30 天前的数据。
    # 日期格式不对、超过 30 天时真实的错误码没有核实，这里的 40058 是模拟接口自定的。
    import datetime
    date = str((body or {}).get("date", ""))
    try:
        d = datetime.datetime.strptime(date, "%Y-%m-%d").date()
    except ValueError:
        return err(40058, "invalid date")
    if (datetime.date.today() - d).days > 30:
        return err(40058, "date out of range")
    # 示例数据：工作日已激活的人都活跃，周六 2 人、周日 1 人（数字是虚构的，只为让每天的结果不同）
    active = sum(1 for u in STATE["users"].values() if u["status"] == 1)
    active = {5: min(active, 2), 6: min(active, 1)}.get(d.weekday(), active)
    return ok(active_cnt=active)
