"""第 25–31 章：部门相关接口。"""
from core import route, ok, err, STATE


def children(pid):
    return [d for d in STATE["depts"].values() if d["parentid"] == pid]


def subtree(rid):
    out, todo = [], [rid]
    while todo:
        x = todo.pop(0)
        out.append(STATE["depts"][x])
        todo += [c["id"] for c in sorted(children(x), key=lambda d: -d["order"])]
    return out


@route("GET", "department/simplelist")
def simplelist(q, body, req):
    rid = int(q.get("id", ["1"])[0] or 1)
    if rid not in STATE["depts"]:
        return err(60123, "invalid party id")
    return ok(department_id=[{"id": d["id"], "parentid": d["parentid"], "order": d["order"]} for d in subtree(rid)])


@route("GET", "department/get")
def dept_get(q, body, req):
    v = q.get("id", [""])[0]
    if not v:
        return err(60123, "invalid party id")
    d = STATE["depts"].get(int(v))
    if d is None:
        return err(60123, "invalid party id")
    return ok(department=dict(d))


# 名称规则（创建部门 90205、更新部门 90206）：1~64 个字符，不能含 \:*?"<>|
# 错误码按全局错误码 90313：60001 名称长度不符合、60009 含非法字符
BAD_CHARS = set('\\:*?"<>|')


def name_error(name):
    if not name or len(name) > 64:
        return err(60001, "department name length invalid")
    if any(ch in BAD_CHARS for ch in name):
        return err(60009, "department name contains invalid char")
    return None


@route("POST", "department/create")
def dept_create(q, body, req):
    b = body or {}
    name = str(b.get("name", "")).strip()
    e = name_error(name)
    if e:
        return e
    pid = b.get("parentid")
    # 全局错误码 60004「父部门不存在：需要确认父亲部门ID是否有带」，不带 parentid 也按 60004
    if pid is None or pid not in STATE["depts"]:
        return err(60004, "parent department not found")
    if any(c["name"] == name for c in children(pid)):
        return err(60008, "department existed")
    nid = b.get("id") or (max(STATE["depts"]) + 1)
    if nid in STATE["depts"]:
        # 60008「部门ID或者部门名称已存在」
        return err(60008, "department id existed")
    STATE["depts"][nid] = {"id": nid, "name": name, "name_en": b.get("name_en", ""), "parentid": pid,
                           "order": b.get("order", 0), "department_leader": []}
    return {"errcode": 0, "errmsg": "created", "id": nid}


@route("POST", "department/update")
def dept_update(q, body, req):
    b = body or {}
    did = b.get("id")
    d = STATE["depts"].get(did)
    if d is None:
        return err(60003, "department not found")
    if "name" in b:
        e = name_error(str(b["name"]).strip())
        if e:
            return e
    if "parentid" in b:
        if b["parentid"] not in STATE["depts"]:
            return err(60004, "parent department not found")
        # 不能把部门移到自己或自己的下级下面（全局错误码 60010「部门存在循环关系」）
        if b["parentid"] in [x["id"] for x in subtree(did)]:
            return err(60010, "department has cycle")
    pid = b.get("parentid", d["parentid"])
    name = str(b.get("name", d["name"])).strip()
    if any(c["name"] == name and c["id"] != did for c in children(pid)):
        return err(60008, "department existed")
    for k in ("name_en", "parentid", "order"):
        if k in b:
            d[k] = b[k]
    d["name"] = name
    return {"errcode": 0, "errmsg": "updated"}


@route("GET", "department/delete")
def dept_delete(q, body, req):
    v = q.get("id", [""])[0]
    if not v:
        return err(60003, "department not found")
    did = int(v)
    if did not in STATE["depts"]:
        return err(60003, "department not found")
    if STATE["depts"][did]["parentid"] == 0:
        # 全局错误码 60007「不允许删除根部门」
        return err(60007, "not allow to delete root department")
    if children(did):
        return err(60006, "department contains sub-department")
    if any(x[1] == did for x in STATE["membership"]):
        return err(60005, "department contains user")
    del STATE["depts"][did]
    return {"errcode": 0, "errmsg": "deleted"}
