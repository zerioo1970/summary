"""第 43–45 章：异步导入。batch/syncuser（90980）、batch/replaceuser（90981）、
batch/replaceparty（90982）、batch/getresult（90983）。

文件来自第 42 章的 media/upload（h_42_media.py），按官方 CSV 模板解析：
  成员模板 batch_user_sample.csv 表头：
    姓名,账号,手机号,邮箱,企业邮箱,所在部门,职位,性别,是否部门内领导,排序,别名,地址,座机,禁用,禁用项说明：(0-启用;1-禁用)
    所在部门写部门 ID，多个用分号分隔；性别写「男」「女」；是否部门内领导、排序也用分号分隔，和部门按位置对应；禁用 0 启用 1 禁用
  部门模板 batch_party_sample.csv 表头：部门名称,部门ID,父部门ID,排序
  两个模板都是带 BOM 的 UTF-8；概述 90979 要求文件必须是 UTF-8。
按表头的列名取值，表头里没有的列不更新（文档：文件中没指定的字段，不更新）。

异步：提交时只登记任务，返回 jobid；getresult 第 1 次返回 status 1（任务开始），
第 2 次返回 status 2（进行中，percentage 50），第 3 次起返回 status 3（完成），
第一次返回完成时才真正改 STATE。所以提交后不查结果就去 user/list_id，看不到变化。

文档没写清、由模拟接口自己定的地方（正文里都标了未核实）：
  - 格子为空时按「不更新这个字段」处理（新成员就是空值）
  - 45026（删除保护）、302003/302004/302006/302007（文件内容问题）、302008（已有任务在进行）、
    40092（文件不是 UTF-8 或缺少必需的列）在提交时直接返回，不等到 getresult
  - 每行的错误码：新成员缺姓名 60112、手机和邮箱都空 60129、账号格式错 40003、手机号被别人占用 60104、
    邮箱被别人占用 60106、部门 ID 不是数字 60123
  - replace_user 的 result 只列文件里的行，被删除的人不列（文档的 result 结构里没有 action）
  - replace_party 的 result 列出文件里的每一行，什么都没变的部门 action 为 0；被删除的部门不列
  - 删除保护的边界：要删的人数 >= 50 且 > 现有人数 20%，或 < 50 且 > 现有人数 80% 时拒绝
  - 全量覆盖部门时，有成员或子部门的部门暂不删除，记下来；之后任何一次成员导入完成后再检查，空了就删
"""
import csv, io, re, time
from core import route, ok, err, STATE
from h_20_user import set_membership, remove_user, mobile_owner, email_owner
from h_30_dept import children

USER_COLS = {"姓名": "name", "账号": "userid", "手机号": "mobile", "邮箱": "email", "企业邮箱": "biz_mail",
             "所在部门": "department", "职位": "position", "性别": "gender", "是否部门内领导": "is_leader_in_dept",
             "排序": "order", "别名": "alias", "地址": "address", "座机": "telephone", "禁用": "disable"}
PARTY_COLS = {"部门名称": "name", "部门ID": "id", "父部门ID": "parentid", "排序": "order"}
THREE_DAYS = 3 * 24 * 3600


def _jobs():
    return STATE["extra"].setdefault("jobs", {})


def _load_media(body):
    """返回 (csv 文本, None) 或 (None, 错误 JSON)。"""
    mid = str((body or {}).get("media_id", ""))
    if not mid:
        return None, err(41006, "media_id missing")
    m = STATE["extra"].get("media", {}).get(mid)
    if m is None or time.time() - m["created_at"] > THREE_DAYS:
        return None, err(40007, "invalid media_id")
    try:
        text = m["data"].decode("utf-8-sig")
    except UnicodeDecodeError:
        return None, err(40092, "invalid import file content: not utf-8")
    return text, None


def _rows(text, cols):
    """按表头列名读成字典列表；只保留认识的列，键换成英文字段名。"""
    reader = csv.reader(io.StringIO(text))
    header = next(reader, [])
    keys = [cols.get(h.strip()) for h in header]
    rows = []
    for r in reader:
        if not any(c.strip() for c in r):
            continue
        rows.append({k: (r[i].strip() if i < len(r) else "") for i, k in enumerate(keys) if k})
    return [k for k in keys if k], rows


def _busy():
    return any(not j["done"] for j in _jobs().values())


def _new_job(typ, total, apply_fn):
    jobs = _jobs()
    jobid = f"MOCK_JOB_{len(jobs) + 1:04d}_S0MrnndvRG5fadSlLwiBqiDD"
    jobs[jobid] = {"type": typ, "total": total, "polls": 0, "done": False, "apply": apply_fn, "result": []}
    return ok(jobid=jobid)


def _split(v):
    return [x.strip() for x in v.split(";") if x.strip()] if v else []


# ---------------------------------------------------------------- 成员
def _apply_user_row(r, present):
    """处理文件里的一行成员，返回 result 里的一项。"""
    uid_raw = r.get("userid", "")
    uid = uid_raw.lower()
    res = lambda code, msg: {"userid": uid_raw, "errcode": code, "errmsg": msg}
    if not uid:
        return res(41009, "missing userid")
    if not re.fullmatch(r"[0-9A-Za-z][0-9A-Za-z_\-@.]{0,63}", uid_raw):
        return res(40003, "invalid userid")
    u = STATE["users"].get(uid)
    val = lambda k: r.get(k, "") if k in present else ""
    if u is None and not val("name"):
        return res(60112, "invalid name")
    if u is None and not val("mobile") and not val("email"):
        return res(60129, "mobile and email are both empty")
    if val("mobile") and mobile_owner(val("mobile")) not in (None, uid):
        return res(60104, "mobile existed")
    if val("email") and email_owner(val("email")) not in (None, uid):
        return res(60106, "email existed")
    depts = None
    if val("department"):
        parts = _split(val("department"))
        if not all(p.isdigit() for p in parts):
            return res(60123, "invalid party id")
        depts = [int(p) for p in parts]
    if u is None:
        u = {"userid": uid_raw, "name": "", "department": [], "order": [], "position": "", "mobile": "",
             "gender": "0", "email": "", "biz_mail": "", "is_leader_in_dept": [], "direct_leader": [],
             "avatar": "", "thumb_avatar": "", "telephone": "", "alias": "", "address": "", "open_userid": "",
             "main_department": 0, "status": 4, "enable": 1, "extattr": {"attrs": []},
             "external_position": "", "qr_code": ""}
        STATE["users"][uid] = u
        set_membership(uid, [])
    for k in ("name", "mobile", "email", "biz_mail", "position", "alias", "address", "telephone"):
        if val(k):
            u[k] = val(k)
    if val("gender"):
        u["gender"] = {"男": "1", "女": "2"}.get(val("gender"), "0")
    if depts is not None:
        # 文档：部门 ID 不存在时，在「其他（待设置部门）」下新建（模拟接口里名称用 ID 的文字、上级记为 0，和 h_20 一致）
        for d in depts:
            if d not in STATE["depts"]:
                STATE["depts"][d] = {"id": d, "name": str(d), "name_en": "", "parentid": 0, "order": 0, "department_leader": []}
        if depts != u["department"]:
            set_membership(uid, depts)       # 部门没变时不动「人-部门」记录的顺序
        u["department"] = depts
        lead = [int(x) if x.isdigit() else 0 for x in _split(val("is_leader_in_dept"))]
        order = [int(x) if x.isdigit() else 0 for x in _split(val("order"))]
        u["is_leader_in_dept"] = (lead + [0] * len(depts))[:len(depts)]
        u["order"] = (order + [0] * len(depts))[:len(depts)]
        if u["main_department"] not in depts:
            u["main_department"] = depts[0] if depts else 0
    if val("disable") in ("0", "1"):
        if val("disable") == "1" and u["status"] != 2:
            u["enable"], u["_status0"], u["status"] = 0, u["status"], 2
        elif val("disable") == "0" and u["status"] == 2:
            u["enable"], u["status"] = 1, u.pop("_status0", 1)
    return res(0, "ok")


def _cleanup_pending_depts():
    """全量覆盖部门时暂缓删除的部门：成员导入完成后，空了就删（文档 90982）。"""
    pending = STATE["extra"].get("pending_party_delete", set())
    changed = True
    while changed:
        changed = False
        for d in sorted(pending, reverse=True):
            if d in STATE["depts"] and not children(d) and not any(x[1] == d for x in STATE["membership"]):
                del STATE["depts"][d]
                pending.discard(d)
                changed = True


def _submit_users(q, body, replace):
    if _busy():
        return err(302008, "another batch job is running")
    text, e = _load_media(body)
    if e:
        return e
    present, rows = _rows(text, USER_COLS)
    if "userid" not in present:
        return err(40092, "invalid import file content: missing column 账号")
    ids = [r.get("userid", "").lower() for r in rows if r.get("userid")]
    if len(ids) != len(set(ids)):
        return err(302003, "duplicate userid in import file")
    to_delete = []
    if replace:
        to_delete = [u for u in STATE["users"] if u not in set(ids)]
        n, total = len(to_delete), len(STATE["users"])
        # 文档 90981 的删除保护（边界 50 人这一档文档没写清，这里归到第一种情形）
        if (n >= 50 and n > total * 0.2) or (n < 50 and n > total * 0.8):
            return err(45026, "trigger delete user protection")

    def apply():
        result = [_apply_user_row(r, present) for r in rows]
        for uid in to_delete:
            remove_user(uid)
        _cleanup_pending_depts()
        return result

    return _new_job("replace_user" if replace else "sync_user", len(rows), apply)


@route("POST", "batch/syncuser")
def batch_syncuser(q, body, req):
    return _submit_users(q, body, replace=False)


@route("POST", "batch/replaceuser")
def batch_replaceuser(q, body, req):
    return _submit_users(q, body, replace=True)


# ---------------------------------------------------------------- 部门
@route("POST", "batch/replaceparty")
def batch_replaceparty(q, body, req):
    if _busy():
        return err(302008, "another batch job is running")
    text, e = _load_media(body)
    if e:
        return e
    present, rows = _rows(text, PARTY_COLS)
    if not {"name", "id", "parentid"} <= set(present):
        return err(40092, "invalid import file content: missing column")
    # 文档：部门名称、部门ID、父部门ID 必填，部门ID 必须是数字，根部门 ID 是 1
    for r in rows:
        if not r["name"] or not r["id"].isdigit() or not r["parentid"].isdigit():
            return err(302004, "invalid party tree")
    ids = [int(r["id"]) for r in rows]
    if len(ids) != len(set(ids)):
        return err(302006, "duplicate partyid in import file")
    parent = {int(r["id"]): int(r["parentid"]) for r in rows}
    if parent.get(1) != 0 or any(p != 0 and p not in parent for p in parent.values()) \
            or any(p == 0 for i, p in parent.items() if i != 1):
        return err(302004, "invalid party tree")
    for i in parent:            # 不能有环
        seen, x = set(), i
        while x != 0:
            if x in seen:
                return err(302004, "invalid party tree")
            seen.add(x)
            x = parent[x]
    names = [(int(r["parentid"]), r["name"]) for r in rows]
    if len(names) != len(set(names)):
        return err(302007, "duplicate party name under same parent")

    def apply():
        result = []
        for r in rows:
            did, pid, name = int(r["id"]), int(r["parentid"]), r["name"]
            order = int(r.get("order") or 0) if (r.get("order") or "0").isdigit() else 0
            d = STATE["depts"].get(did)
            action = 0
            if d is None:
                STATE["depts"][did] = {"id": did, "name": name, "name_en": "", "parentid": pid,
                                       "order": order, "department_leader": []}
                action = 1
            else:
                if d["name"] != name:
                    d["name"], action = name, action | 2
                if d["parentid"] != pid:
                    d["parentid"], action = pid, action | 4
                if order and d["order"] != order:          # 文档：排序置空或填 0 不修改
                    d["order"], action = order, action | 8
            result.append({"action": action, "partyid": did, "errcode": 0, "errmsg": "ok"})
        pending = STATE["extra"].setdefault("pending_party_delete", set())
        pending.update(d for d in STATE["depts"] if d not in parent and d != 1)
        _cleanup_pending_depts()
        return result

    return _new_job("replace_party", len(rows), apply)


# ---------------------------------------------------------------- 查询结果
@route("GET", "batch/getresult")
def batch_getresult(q, body, req):
    jobid = q.get("jobid", [""])[0]
    j = _jobs().get(jobid)
    if j is None:
        return err(40088, "invalid jobid")
    j["polls"] += 1
    if j["polls"] == 1:
        return ok(status=1, type=j["type"], total=j["total"], percentage=0, result=[])
    if j["polls"] == 2:
        return ok(status=2, type=j["type"], total=j["total"], percentage=50, result=[])
    if not j["done"]:
        j["result"] = j["apply"]()
        j["done"] = True
    return ok(status=3, type=j["type"], total=j["total"], percentage=100, result=j["result"])
