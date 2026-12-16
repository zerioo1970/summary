"""第 14–24 章：成员相关接口。"""
import copy
from core import route, ok, err, STATE, FAIL_USERS

# user/get 返回的字段（内部用的 enable 不返回，用 status 表示：1 已激活 2 已禁用 4 未激活 5 退出企业）
# _status0 记住禁用前的状态，重新启用时恢复（未激活的人启用后仍是 4，第 19 章）
HIDDEN = {"enable", "_status0"}


def activated(u):
    """是否已激活过企业微信（禁用前是 1 的也算）。"""
    return u["status"] == 1 or (u["status"] == 2 and u.get("_status0") == 1)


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
        u["_status0"] = 4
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
    if "email" in b and b["email"] != u["email"]:
        owner = email_owner(b["email"])
        if owner and owner != uid:
            return err(60106, "email existed")
    if "department" in b:
        if len(b["department"]) > 100:
            return err(60110, "department size exceed limit")   # 文档：不超过 100 个
        for d in b["department"]:
            if d not in STATE["depts"]:
                return err(60003, "department not found")
    # 全局错误码 60132：is_leader_in_dept 和 department 的元素个数不一致
    if "is_leader_in_dept" in b:
        n = len(b["department"]) if "department" in b else len(u["department"])
        if len(b["is_leader_in_dept"]) != n:
            return err(60132, "is_leader_in_dept size not match department")
    for k in ("name", "position", "gender", "email", "telephone", "alias", "address", "direct_leader", "main_department"):
        if k in b:
            u[k] = b[k]
    # 已激活的成员，手机号要本人修改：参数被忽略，但不报错（官方文档的说法）
    if "mobile" in b and not activated(u):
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
        if u["enable"] == 0 and u["status"] != 2:
            u["_status0"] = u["status"]
            u["status"] = 2
        elif u["enable"] == 1 and u["status"] == 2:
            u["status"] = u.pop("_status0", 1)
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
        # 全局错误码 40032「不合法的UserID列表长度」，说明里写明批量删除成员最多 200 人
        return err(40032, "invalid userid list size")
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
    b = body or {}
    users, parties, tags = b.get("user", []), b.get("party", []), b.get("tag", [])
    if not users and not parties and not tags:
        return err(40031, "invalid user list")
    res = ok()
    bad_u = [x for x in users if x.lower() not in STATE["users"]]
    bad_p = [x for x in parties if x not in STATE["depts"]]
    bad_t = [x for x in tags if x not in STATE["tags"]]
    if bad_u:
        res["invaliduser"] = bad_u
    if bad_p:
        res["invalidparty"] = bad_p
    if bad_t:
        res["invalidtag"] = bad_t
    return res


@route("GET", "corp/get_join_qrcode")
def join_qrcode(q, body, req):
    size = q.get("size_type", ["2"])[0]
    if size not in ("1", "2", "3", "4"):
        return err(40058, "invalid size_type")
    return ok(join_qrcode=f"https://work.weixin.qq.com/wework_admin/genqrcode?action=join&vcode=mock{size}&r=0&size=3")


@route("POST", "user/get_active_stat")
def active_stat(q, body, req):
    date = str((body or {}).get("date", ""))
    if len(date) != 10 or date[4] != "-" or date[7] != "-":
        return err(40058, "invalid date")
    active = sum(1 for u in STATE["users"].values() if u["status"] == 1)
    return ok(active_cnt=active)
