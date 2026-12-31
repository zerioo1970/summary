"""模拟企业微信通讯录接口，用来实测本书代码的逻辑（读者不需要）。

启动：python3 tools/mock_wecom.py（端口用环境变量 MOCK_PORT，默认 18100）
返回格式按官方文档（2026-12 核对）。errmsg 里带 mock 字样的是模拟接口自拟的，真实服务器原文未核实。

两种 Secret（本书的重点）：
  corpsecret 里含「自建应用」四个字的算自建应用 token，写成 wrong 的报 40001，其余算通讯录同步 token。
  （真实服务器当然不是按字面判断的，这只是为了让示例代码里的占位 Secret 能演示两种 token。）
  - 通讯录同步 token 调 user/get、department/get → 48009（全局错误码 48009；假定 IP 都是新 IP）
  - 自建应用 token 调写入接口、user/list_id → 48002（全局错误码 48002 第 1 条；list_id 返回哪个码 ⚠ 未核实）
  - 标签属于创建它的那种 token，另一种 token 给它加人 → 60011（全局错误码 60011 第 2 条）
    （自建应用 token 可以建标签、给自己建的标签加人，⚠ 未实机验证）

环境变量（演示特殊情况）：
  MOCK_PORT          端口
  MOCK_BLOCK_IP      sync / app / all：这种 token 调业务接口时返回 60020（可信 IP 没配）
  MOCK_VISIBLE       自建应用的可见范围，逗号分隔的部门 ID，默认 1（根部门 = 全公司）
  MOCK_OLD_APP=1     模拟 2022-06-20 以前建的应用：user/get 返回手机号等敏感字段（默认不返回）
  MOCK_READONLY=1    通讯录同步权限设成「只读」：写接口返回 48002（⚠ 真实错误码未核实）
  MOCK_TTL           access_token 有效秒数，默认 7200
  MOCK_RATE_LIMIT    除 gettoken 外最多允许调用几次，超过返回 45009
  MOCK_DELAY         每个请求先等几秒再返回（演示超时）
  MOCK_PAGE          user/list_id 每页最多返回几条（演示分页），默认按请求的 limit
"""
import copy, json, os, re, sys, threading, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs

E = os.environ.get
BLOCK_IP = E("MOCK_BLOCK_IP", "")
VISIBLE = [int(x) for x in E("MOCK_VISIBLE", "1").split(",") if x]
OLD_APP = E("MOCK_OLD_APP", "") == "1"
READONLY = E("MOCK_READONLY", "") == "1"
TTL = int(E("MOCK_TTL", "7200"))
RATE = int(E("MOCK_RATE_LIMIT", "0"))
DELAY = float(E("MOCK_DELAY", "0"))
PAGE = int(E("MOCK_PAGE", "0"))

# ---------------------------------------------------------------- 示例企业「示例科技有限公司」
DEPTS = {
    1: {"id": 1, "name": "示例科技有限公司", "name_en": "", "department_leader": [], "parentid": 0, "order": 100000000},
    2: {"id": 2, "name": "销售部", "name_en": "", "department_leader": ["zhangsan"], "parentid": 1, "order": 100000000},
    3: {"id": 3, "name": "技术部", "name_en": "", "department_leader": ["lisi"], "parentid": 1, "order": 99999000},
}


def _u(userid, name, depts, position, mobile, gender, status):
    return {"userid": userid, "name": name, "department": depts, "order": [0] * len(depts),
            "position": position, "mobile": mobile, "gender": gender, "email": "", "biz_mail": "",
            "is_leader_in_dept": [0] * len(depts), "direct_leader": [], "avatar": "", "thumb_avatar": "",
            "telephone": "", "alias": "", "address": "", "open_userid": "", "main_department": depts[-1],
            "extattr": {"attrs": []}, "status": status, "qr_code": "", "external_position": ""}


USERS = {
    "zhangsan": _u("zhangsan", "张三", [1, 2], "销售经理", "13800000001", "1", 1),
    "lisi": _u("lisi", "李四", [3], "开发工程师", "13800000002", "2", 1),
    "zhaoliu": _u("zhaoliu", "赵六", [2], "销售员", "13800000004", "1", 4),
}
USERS["zhangsan"]["is_leader_in_dept"] = [0, 1]
USERS["lisi"]["is_leader_in_dept"] = [1]
TAGS = {}          # tagid -> {"tagname", "userlist", "partylist", "owner"}
LOCK = threading.Lock()

SENSITIVE = ["mobile", "gender", "email", "biz_mail", "avatar", "thumb_avatar", "qr_code", "address"]
WRITE_APIS = {"user/create", "user/update", "user/delete", "department/create", "department/update",
              "department/delete", "tag/create", "tag/addtagusers"}
SYNC_DENY = {"user/get", "department/get"}
APP_DENY = (WRITE_APIS - {"tag/create", "tag/addtagusers"}) | {"user/list_id"}   # 自建应用可以建自己的标签（⚠ 未实机验证）


def err(code, msg):
    return {"errcode": code, "errmsg": f"{msg}, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e={code}"}


def ok(**kw):
    d = {"errcode": 0, "errmsg": "ok"}
    d.update(kw)
    return d


# ---------------------------------------------------------------- 凭证
TOKENS = {}        # token -> (种类 sync/app, 过期时间)
CALLS = [0]


def gettoken(q):
    corpid = q.get("corpid", [""])[0]
    secret = q.get("corpsecret", [""])[0]
    # 检查顺序按真实服务器实测：先看参数齐不齐，再看企业 ID
    if not secret:
        return err(41004, "corpsecret missing")
    if not corpid:
        return err(41002, "corpid missing")
    if not corpid.startswith("ww"):
        return err(40013, "invalid corpid")
    if secret == "wrong":
        return err(40001, "invalid credential")
    kind = "app" if "自建应用" in secret else "sync"
    t = f"MOCK_{kind.upper()}_TOKEN_{len(TOKENS) + 1:04d}_0123456789abcdef"
    TOKENS[t] = (kind, time.time() + TTL)
    return ok(access_token=t, expires_in=TTL)


def check(q, path):
    """返回 (种类, 错误)。"""
    if "access_token" not in q:
        return None, err(41001, "access_token missing")
    t = q["access_token"][0]
    if t not in TOKENS:
        return None, err(40014, "invalid access_token")
    kind, exp = TOKENS[t]
    if time.time() > exp:
        return None, err(42001, "access_token expired")
    if BLOCK_IP in (kind, "all"):
        return None, err(60020, "not allow to access from your ip")
    if RATE:
        CALLS[0] += 1
        if CALLS[0] > RATE:
            return None, err(45009, "api freq out of limit")
    if kind == "sync" and path in SYNC_DENY:
        return None, err(48009, "api forbidden, mock: contact sync secret cannot read details from new ip")
    if kind == "app" and path in APP_DENY:
        return None, err(48002, "api forbidden, mock: app secret cannot call this api")
    if kind == "sync" and READONLY and path in WRITE_APIS:
        return None, err(48002, "api forbidden, mock: contact sync is read only")
    return kind, None


# ---------------------------------------------------------------- 可见范围
def subtree(rid):
    out, todo = [], [rid]
    while todo:
        x = todo.pop(0)
        if x in DEPTS:
            out.append(x)
            kids = sorted([d for d in DEPTS.values() if d["parentid"] == x], key=lambda d: -d["order"])
            todo += [d["id"] for d in kids]
    return out


def visible_depts(kind):
    if kind == "sync":
        return subtree(1)
    s = []
    for v in VISIBLE:
        s += [d for d in subtree(v) if d not in s]
    return s


def user_visible(kind, u):
    return kind == "sync" or any(d in visible_depts(kind) for d in u["department"])


# ---------------------------------------------------------------- 接口
def user_list_id(kind, q, b):
    limit = int(b.get("limit", 10000))
    if limit < 1 or limit > 10000:
        return err(40058, "invalid limit")
    if PAGE:
        limit = min(limit, PAGE)
    recs = [{"userid": u["userid"], "department": d} for u in USERS.values() for d in u["department"]]
    cur = str(b.get("cursor") or "0")
    start = int(cur) if cur.isdigit() else 0
    end = min(start + limit, len(recs))
    return ok(next_cursor=str(end) if end < len(recs) else "", dept_user=recs[start:end])


def dept_simplelist(kind, q, b):
    rid = q.get("id", [""])[0]
    ids = visible_depts(kind)
    if rid:
        if int(rid) not in DEPTS:
            return err(60123, "invalid party id")
        ids = [x for x in subtree(int(rid)) if x in ids]
    return ok(department_id=[{"id": x, "parentid": DEPTS[x]["parentid"], "order": DEPTS[x]["order"]} for x in ids])


def dept_get(kind, q, b):
    v = q.get("id", [""])[0]
    if not v.isdigit() or int(v) not in DEPTS:
        return err(60123, "invalid party id")
    if int(v) not in visible_depts(kind):
        return err(60011, "no privilege to access/modify contact/party/agent")
    return ok(department=copy.deepcopy(DEPTS[int(v)]))


def user_get(kind, q, b):
    uid = q.get("userid", [""])[0].lower()
    if not uid:
        return err(41009, "missing userid")
    u = USERS.get(uid)
    if u is None or not user_visible(kind, u):
        return err(60111, "userid not found")
    d = copy.deepcopy(u)
    d.pop("enable", None)
    vis = visible_depts(kind)
    keep = [i for i, x in enumerate(d["department"]) if x in vis]
    for k in ("department", "order", "is_leader_in_dept"):
        d[k] = [d[k][i] for i in keep]
    if not OLD_APP:
        for k in SENSITIVE:
            d.pop(k, None)
        d["gender"] = "0"
    return ok(**d)


def mobile_owner(m):
    for u in USERS.values():
        if m and u["mobile"] == m:
            return u["userid"]
    return None


def user_create(kind, q, b):
    uid = str(b.get("userid", "")).strip()
    name = str(b.get("name", "")).strip()
    if not uid:
        return err(41009, "missing userid")
    if not re.fullmatch(r"[0-9A-Za-z][0-9A-Za-z_\-@.]{0,63}", uid):
        return err(40003, "invalid userid")
    if not name or len(name) > 64:
        return err(60112, "invalid name")
    if uid.lower() in USERS:
        return err(60102, "userid existed")
    mobile, email = str(b.get("mobile", "")), str(b.get("email", ""))
    if not mobile and not email:
        return err(60129, "mobile and email are both empty")
    if mobile and not re.fullmatch(r"[0-9+\- ]{1,32}", mobile):
        return err(60103, "invalid mobile")
    if mobile and mobile_owner(mobile):
        return err(60104, "mobile existed")
    depts = [d for d in (b.get("department") or []) if d != 0]
    if not isinstance(b.get("department", []), list):
        return err(40058, "invalid department")
    created = []
    for d in depts:
        if d not in DEPTS:
            # 官方 90195：填写的部门不存在时，在「其他（待设置部门）」下新建对应部门（新部门叫什么 ⚠ 未核实）
            DEPTS[d] = {"id": d, "name": str(d), "name_en": "", "department_leader": [], "parentid": 1, "order": 0}
            created.append({"name": str(d), "id": d})
    u = _u(uid.lower(), name, depts or [1], str(b.get("position", "")), mobile, str(b.get("gender", "0")), 4)
    u["email"] = email
    u["enable"] = int(b.get("enable", 1))
    if u["enable"] == 0:
        u["status"] = 2
    USERS[uid.lower()] = u
    res = {"errcode": 0, "errmsg": "created"}
    if created:
        res["created_department_list"] = {"department_info": created}
    return res


def user_update(kind, q, b):
    uid = str(b.get("userid", "")).lower()
    if not uid:
        return err(41009, "missing userid")
    u = USERS.get(uid)
    if u is None:
        return err(60111, "userid not found")
    if "mobile" in b and b["mobile"] != u["mobile"] and mobile_owner(b["mobile"]):
        return err(60104, "mobile existed")
    if "department" in b:
        for d in b["department"]:
            if d not in DEPTS:
                return err(60003, "department not found")     # ⚠ 更新时部门不存在的错误码未核实
    for k in ("name", "position", "gender", "email", "telephone", "alias", "address", "main_department"):
        if k in b:
            u[k] = b[k]
    if "mobile" in b and u["status"] != 1:       # 已激活的成员，手机号参数被忽略但不报错（90197）
        u["mobile"] = b["mobile"]
    if "department" in b:
        u["department"] = list(b["department"])
        u["order"] = [0] * len(u["department"])
        u["is_leader_in_dept"] = [0] * len(u["department"])
        if u["main_department"] not in u["department"]:
            u["main_department"] = u["department"][0]
    if "enable" in b:
        if int(b["enable"]) == 0 and u["status"] != 2:
            u["_status0"], u["status"] = u["status"], 2
        elif int(b["enable"]) == 1 and u["status"] == 2:
            u["status"] = u.pop("_status0", 1)
    return {"errcode": 0, "errmsg": "updated"}


def user_delete(kind, q, b):
    uid = q.get("userid", [""])[0].lower()
    if not uid:
        return err(41009, "missing userid")
    if uid not in USERS:
        return err(60111, "userid not found")
    del USERS[uid]
    for t in TAGS.values():
        if uid in t["userlist"]:
            t["userlist"].remove(uid)
    return {"errcode": 0, "errmsg": "deleted"}


BAD = set('\\:*?"<>|｜')


def dept_create(kind, q, b):
    name = str(b.get("name", "")).strip()
    if not name or len(name) > 64:
        return err(60001, "department name length invalid")
    if any(c in BAD for c in name):
        return err(60009, "department name contains invalid char")
    pid = b.get("parentid")
    if pid not in DEPTS:
        return err(60004, "parent department not found")
    if any(d["name"] == name and d["parentid"] == pid for d in DEPTS.values()):
        return err(60008, "department existed")
    nid = b.get("id") or max(DEPTS) + 1
    if nid in DEPTS:
        return err(60008, "department existed")
    DEPTS[nid] = {"id": nid, "name": name, "name_en": "", "department_leader": [], "parentid": pid, "order": b.get("order", 0)}
    return {"errcode": 0, "errmsg": "created", "id": nid}


def dept_update(kind, q, b):
    d = DEPTS.get(b.get("id"))
    if d is None:
        return err(60003, "department not found")
    name = str(b.get("name", d["name"])).strip()
    if not name or len(name) > 64:
        return err(60001, "department name length invalid")
    if any(c in BAD for c in name):
        return err(60009, "department name contains invalid char")
    pid = b.get("parentid", d["parentid"])
    if pid not in DEPTS and d["parentid"] != 0:
        return err(60004, "parent department not found")
    if "parentid" in b and pid in subtree(d["id"]):
        return err(60010, "department has cycle")
    if any(x["name"] == name and x["parentid"] == pid and x["id"] != d["id"] for x in DEPTS.values()):
        return err(60008, "department existed")
    d["name"], d["parentid"] = name, pid
    if "order" in b:
        d["order"] = b["order"]
    return {"errcode": 0, "errmsg": "updated"}


def dept_delete(kind, q, b):
    v = q.get("id", [""])[0]
    if not v.isdigit() or int(v) not in DEPTS:
        return err(60003, "department not found")
    did = int(v)
    if DEPTS[did]["parentid"] == 0:
        return err(60007, "not allow to delete root department")
    if any(d["parentid"] == did for d in DEPTS.values()):
        return err(60006, "department contains sub-department")
    if any(did in u["department"] for u in USERS.values()):
        return err(60005, "department contains user")
    del DEPTS[did]
    return {"errcode": 0, "errmsg": "deleted"}


def tag_create(kind, q, b):
    name = str(b.get("tagname", "")).strip()
    if not name or len(name) > 32:
        return err(40072, "invalid tagname length")
    if any(t["tagname"] == name for t in TAGS.values()):
        return err(40071, "tagname existed")
    tid = b.get("tagid") or max(TAGS or [0]) + 1
    if tid in TAGS:
        return err(40068, "invalid tagid")
    TAGS[tid] = {"tagname": name, "userlist": [], "partylist": [], "owner": kind}
    return {"errcode": 0, "errmsg": "created", "tagid": tid}


def tag_add(kind, q, b):
    t = TAGS.get(b.get("tagid"))
    if t is None:
        return err(40068, "invalid tagid")
    if t["owner"] != kind:
        return err(60011, "no privilege to access/modify contact/party/agent")
    ul, pl = b.get("userlist", []), b.get("partylist", [])
    if not isinstance(ul, list) or not isinstance(pl, list) or (not ul and not pl):
        return err(40035, "invalid parameter")
    bad_u = [x for x in ul if str(x).lower() not in USERS]
    bad_p = [x for x in pl if x not in DEPTS]
    if len(bad_u) == len(ul) and len(bad_p) == len(pl):
        return err(40070, "all list invalid")
    for x in ul:
        if x not in bad_u and str(x).lower() not in t["userlist"]:
            t["userlist"].append(str(x).lower())
    for x in pl:
        if x not in bad_p and x not in t["partylist"]:
            t["partylist"].append(x)
    res = ok()
    if bad_u:
        res["invalidlist"] = "|".join(bad_u)
    if bad_p:
        res["invalidparty"] = bad_p
    return res


def tag_get(kind, q, b):
    v = q.get("tagid", [""])[0]
    t = TAGS.get(int(v)) if v.isdigit() else None
    if t is None:
        return err(40068, "invalid tagid")
    users = [{"userid": x, "name": USERS[x]["name"]} for x in t["userlist"] if x in USERS and user_visible(kind, USERS[x])]
    return ok(tagname=t["tagname"], userlist=users, partylist=list(t["partylist"]))


ROUTES = {
    ("POST", "user/list_id"): user_list_id, ("GET", "department/simplelist"): dept_simplelist,
    ("GET", "department/get"): dept_get, ("GET", "user/get"): user_get,
    ("POST", "user/create"): user_create, ("POST", "user/update"): user_update, ("GET", "user/delete"): user_delete,
    ("POST", "department/create"): dept_create, ("POST", "department/update"): dept_update,
    ("GET", "department/delete"): dept_delete, ("POST", "tag/create"): tag_create,
    ("POST", "tag/addtagusers"): tag_add, ("GET", "tag/get"): tag_get,
}


class H(BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def send(self, res):
        data = json.dumps(res, ensure_ascii=False).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def handle_req(self, method):
        if DELAY:
            time.sleep(DELAY)
        u = urlparse(self.path)
        q = parse_qs(u.query)
        raw = self.rfile.read(int(self.headers.get("Content-Length") or 0)) if method == "POST" else b""
        path = u.path.replace("/cgi-bin/", "", 1).lstrip("/")
        shown = raw.decode("utf-8", "replace")
        print(method, path, shown, file=sys.stderr, flush=True)
        with LOCK:
            if path == "gettoken" and method == "GET":
                return self.send(gettoken(q))
            fn = ROUTES.get((method, path))
            if fn is None:
                return self.send(err(404, f"mock: unknown api {method} {path}"))
            kind, e = check(q, path)
            if e:
                return self.send(e)
            try:
                body = json.loads(raw) if raw else {}
            except ValueError:
                return self.send(err(40058, "invalid json"))   # 全局错误码 40058 第 1 条：json 不合法
            self.send(fn(kind, q, body if isinstance(body, dict) else {}))

    def do_GET(self):
        self.handle_req("GET")

    def do_POST(self):
        self.handle_req("POST")


ThreadingHTTPServer(("127.0.0.1", int(E("MOCK_PORT", "18100"))), H).serve_forever()
