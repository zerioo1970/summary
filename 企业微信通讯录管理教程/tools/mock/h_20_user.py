"""第 14–24 章：成员相关接口。

额外的环境变量：
  MOCK_SENSITIVE_HIDDEN=1  模拟「2022-06-20 以后新建的自建应用」调 user/get：
                           不返回头像、手机、邮箱、企业邮箱、个人二维码、地址，性别返回 "0"（文档 90196）。
                           真实服务器是「不返回字段」还是「返回空字符串」未核实，这里按不返回字段处理。
"""
import copy, os, re
from core import route, ok, err, STATE, FAIL_USERS

# user/get 返回的字段（内部用的 enable 不返回，用 status 表示：1 已激活 2 已禁用 4 未激活 5 退出企业）
# _status0 记住禁用前的状态，重新启用时恢复（未激活的人启用后仍是 4，第 19 章）
HIDDEN = {"enable", "_status0"}


def activated(u):
    """是否已激活过企业微信（禁用前是 1 的也算）。"""
    return u["status"] == 1 or (u["status"] == 2 and u.get("_status0") == 1)
SENSITIVE = {"mobile", "email", "biz_mail", "avatar", "thumb_avatar", "qr_code", "address"}
SENSITIVE_HIDDEN = os.environ.get("MOCK_SENSITIVE_HIDDEN", "") == "1"


def user_out(u):
    d = {k: v for k, v in u.items() if k not in HIDDEN}
    if SENSITIVE_HIDDEN:
        d = {k: v for k, v in d.items() if k not in SENSITIVE}
        d["gender"] = "0"        # 文档：不可获取时性别返回 0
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
    # 文档 90195：userid 只能由数字、字母和 _-@. 组成，第一个字符必须是数字或字母
    if not re.fullmatch(r"[0-9A-Za-z][0-9A-Za-z_\-@.]{0,63}", uid):
        return err(40003, "invalid userid")
    if not name:
        return err(60112, "invalid name")        # 全局错误码 90313：成员name参数不合法（不能为空）
    if uid.lower() in STATE["users"]:
        return err(60102, "userid existed")
    mobile = str(b.get("mobile", ""))
    email = str(b.get("email", ""))
    if not mobile and not email:
        return err(60129, "mobile and email are both empty")   # 90195：mobile/email 二者不能同时为空
    if mobile and mobile_owner(mobile):
        return err(60104, "mobile existed")
    if email and email_owner(email):
        return err(60106, "email existed")
    # 文档 90195：不填 department 或填 0 时，成员放在「其他（待设置部门）」下；
    # 填写的部门不存在时，在「其他（待设置部门）」下新建对应部门，返回 created_department_list（不报 60003）。
    # 「待设置部门」的 ID、新建部门的名称在真实服务器上是什么未核实：
    # 模拟接口里不填部门时 department 为空数组，新建的部门名称用部门 ID 的文字、上级记为 0。
    depts = [d for d in (b.get("department") or []) if d != 0]
    created = []
    for d in depts:
        if d not in STATE["depts"]:
            STATE["depts"][d] = {"id": d, "name": str(d), "name_en": "", "parentid": 0, "order": 0, "department_leader": []}
            created.append({"name": str(d), "id": d})
    u = {"userid": uid, "name": name, "department": list(depts), "order": b.get("order") or [0] * len(depts),
         "position": b.get("position", ""), "mobile": mobile, "gender": str(b.get("gender", "0")),
         "email": email, "biz_mail": "", "is_leader_in_dept": b.get("is_leader_in_dept") or [0] * len(depts),
         "direct_leader": b.get("direct_leader", []), "avatar": "", "thumb_avatar": "", "telephone": b.get("telephone", ""),
         "alias": b.get("alias", ""), "address": b.get("address", ""), "open_userid": "",
         "main_department": b.get("main_department", depts[0] if depts else 0), "status": 4, "enable": int(b.get("enable", 1)),
         "extattr": {"attrs": []}, "external_position": "", "qr_code": ""}
    if u["enable"] == 0:
        u["_status0"] = 4
        u["status"] = 2
    STATE["users"][uid.lower()] = u
    set_membership(uid.lower(), depts)
    res = {"errcode": 0, "errmsg": "created"}
    if created:
        res["created_department_list"] = {"department_info": created}
    return res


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
    # 文档 95402：mobile 长度 5~32 个字节；格式不对时真实服务器返回哪个错误码未核实，
    # 这里借用全局错误码里的 60103（手机号码不合法：字符仅支持数字、加号和减号）
    if not re.fullmatch(r"[0-9+\- ]{5,32}", mobile):
        return err(60103, "invalid mobile")
    owner = mobile_owner(mobile)
    if not owner:
        return err(46004, "user no exist")
    return ok(userid=owner)


@route("POST", "user/get_userid_by_email")
def user_by_email(q, body, req):
    b = body or {}
    email = str(b.get("email", ""))
    # 邮箱为空或格式不对时真实服务器返回哪个错误码未核实，这里借用 60105（邮箱不合法）
    if not re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s]+", email):
        return err(60105, "invalid email")
    # 文档 95895：email_type 1 = 企业邮箱（默认），2 = 个人邮箱（user/get 里的 email 字段）
    email_type = b.get("email_type", 1)
    field = "email" if email_type == 2 else "biz_mail"
    for u in STATE["users"].values():
        if u[field] and u[field].lower() == email.lower():
            return ok(userid=u["userid"])
    return err(46004, "user no exist")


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
