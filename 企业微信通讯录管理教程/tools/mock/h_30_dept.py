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


@route("POST", "department/create")
def dept_create(q, body, req):
    b = body or {}
    name = str(b.get("name", "")).strip()
    if not name:
        return err(60001, "department name is empty")
    pid = b.get("parentid")
    if pid is None:
        return err(60009, "missing parentid")
    if pid not in STATE["depts"]:
        return err(60004, "parent department not found")
    if any(c["name"] == name for c in children(pid)):
        return err(60008, "department existed")
    nid = b.get("id") or (max(STATE["depts"]) + 1)
    if nid in STATE["depts"]:
        return err(60010, "department id existed")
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
    if "parentid" in b:
        if b["parentid"] not in STATE["depts"]:
            return err(60004, "parent department not found")
        # 不能把部门移到自己下面
        if b["parentid"] in [x["id"] for x in subtree(did)]:
            return err(60011, "no privilege to access/modify contact/party/agent")
    pid = b.get("parentid", d["parentid"])
    name = b.get("name", d["name"])
    if any(c["name"] == name and c["id"] != did for c in children(pid)):
        return err(60008, "department existed")
    for k in ("name", "name_en", "parentid", "order"):
        if k in b:
            d[k] = b[k]
    return {"errcode": 0, "errmsg": "updated"}


@route("GET", "department/delete")
def dept_delete(q, body, req):
    v = q.get("id", [""])[0]
    if not v:
        return err(60003, "department not found")
    did = int(v)
    if did not in STATE["depts"]:
        return err(60003, "department not found")
    if did == 1:
        return err(60011, "no privilege to access/modify contact/party/agent")
    if children(did):
        return err(60006, "department contains sub-department")
    if any(x[1] == did for x in STATE["membership"]):
        return err(60005, "department contains user")
    del STATE["depts"][did]
    return {"errcode": 0, "errmsg": "deleted"}
