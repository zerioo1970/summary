"""模拟企业微信服务端：核心部分（服务器、凭证检查、示例企业数据、路由注册）。

各章用到的接口写在同目录的 h_*.py 里，用 @route 注册，启动时按文件名顺序自动加载。
返回格式按官方文档；真实服务器的报错另外用假 corpid/token 实测。

环境变量（用来演示特殊情况）：
  MOCK_PORT        端口，默认 18080
  MOCK_TOKEN_TTL   access_token 有效秒数，默认 7200（演示过期时设成 3）
  MOCK_RATE_LIMIT  除 gettoken 外最多允许调用几次，超过返回 45009（演示频率限制）
  MOCK_DELAY       每个请求先等待几秒再返回（演示超时）
  MOCK_FAIL_USERS  逗号分隔的 userid，user/get 读这些人时返回 60111（演示部分失败）
"""
import copy, json, os, sys, time, threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs

# ---------------------------------------------------------------- 示例企业数据
# 全书统一用这家「示例科技有限公司」，各章的运行结果都基于它。
# 部门 4 和部门 2 都叫「销售部」，用来演示重名（第 40 章）。
DEPTS0 = {
    1: {"id": 1, "name": "示例科技有限公司", "name_en": "", "parentid": 0, "order": 100000000, "department_leader": []},
    2: {"id": 2, "name": "销售部", "name_en": "", "parentid": 1, "order": 99999000, "department_leader": ["zhangsan"]},
    3: {"id": 3, "name": "华东区", "name_en": "", "parentid": 1, "order": 99998000, "department_leader": ["wangwu"]},
    4: {"id": 4, "name": "销售部", "name_en": "", "parentid": 3, "order": 99997000, "department_leader": []},
}

def _u(userid, name, mobile, position, gender, depts, main):
    return {"userid": userid, "name": name, "department": depts, "order": [0] * len(depts),
            "position": position, "mobile": mobile, "gender": gender, "email": "",
            "biz_mail": "", "is_leader_in_dept": [0] * len(depts), "direct_leader": [],
            "avatar": "", "thumb_avatar": "", "telephone": "", "alias": "", "address": "",
            "open_userid": "", "main_department": main, "status": 1, "enable": 1,
            "extattr": {"attrs": []}, "external_position": "", "qr_code": ""}

USERS0 = {
    "zhangsan": _u("zhangsan", "张三", "13800000001", "销售经理", "1", [1, 2], 2),
    "lisi": _u("lisi", "李四", "13800000002", "销售员", "2", [2], 2),
    "wangwu": _u("wangwu", "王五", "13800000003", "区域经理", "1", [3], 3),
    "zhaoliu": _u("zhaoliu", "赵六", "13800000004", "销售员", "1", [3, 4], 4),
    "sunqi": _u("sunqi", "孙七", "13800000005", "行政专员", "2", [1], 1),
}
USERS0["zhangsan"]["is_leader_in_dept"] = [0, 1]
USERS0["wangwu"]["is_leader_in_dept"] = [1]
USERS0["zhangsan"]["email"] = "zhangsan@example.com"   # 第 16 章用邮箱查账号
USERS0["lisi"]["status"] = 4                           # 李四未激活：手机号可以由接口修改（第 18 章）

# 「人-部门」记录的顺序（user/list_id 按这个顺序返回，第 13 章的输出依赖它）
MEMBERSHIP0 = [("zhangsan", 1), ("lisi", 2), ("zhangsan", 2), ("wangwu", 3),
               ("zhaoliu", 3), ("zhaoliu", 4), ("sunqi", 1)]

TAGS0 = {
    1: {"tagid": 1, "tagname": "管理层", "userlist": ["zhangsan", "wangwu"], "partylist": []},
    2: {"tagid": 2, "tagname": "华东区项目组", "userlist": ["zhaoliu"], "partylist": [3]},
}

# 每次启动都是一份全新的数据，所以每次运行程序看到的初始状态相同
STATE = {
    "depts": copy.deepcopy(DEPTS0),
    "users": copy.deepcopy(USERS0),
    "membership": list(MEMBERSHIP0),
    "tags": copy.deepcopy(TAGS0),
    "extra": {},            # 各章自己需要保存的东西（上传的文件、异步任务等）
}
LOCK = threading.Lock()

# ---------------------------------------------------------------- 凭证与限制
TOKEN_PREFIX = "MOCK_ACCESS_TOKEN_"
_tokens = {}               # token -> 过期时间
_calls = [0]
TTL = int(os.environ.get("MOCK_TOKEN_TTL", "7200"))
RATE = int(os.environ.get("MOCK_RATE_LIMIT", "0"))
DELAY = float(os.environ.get("MOCK_DELAY", "0"))
FAIL_USERS = set(filter(None, os.environ.get("MOCK_FAIL_USERS", "").split(",")))


def err(code, msg):
    """和真实服务器一样的错误格式（hint 和 ip 是假的）。"""
    return {"errcode": code, "errmsg": f"{msg}, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e={code}"}


def ok(**kw):
    d = {"errcode": 0, "errmsg": "ok"}
    d.update(kw)
    return d


def new_token():
    t = TOKEN_PREFIX + str(len(_tokens) + 1).zfill(4) + "_0123456789abcdef"
    _tokens[t] = time.time() + TTL
    return t


def check_token(q):
    """返回 None 表示 token 正常，否则返回错误 JSON。"""
    if "access_token" not in q:
        return err(41001, "access_token missing")
    t = q["access_token"][0]
    if t not in _tokens:
        return err(40014, "invalid access_token")
    if time.time() > _tokens[t]:
        return err(42001, "access_token expired")
    if RATE:
        _calls[0] += 1
        if _calls[0] > RATE:
            return err(45009, "api freq out of limit")
    return None


# ---------------------------------------------------------------- 路由
ROUTES = {}   # (方法, 路径) -> 函数


def route(method, path, need_token=True):
    """注册接口。path 不含 /cgi-bin 前缀，例如 "user/get"。
    处理函数签名：fn(q, body, req) -> dict 或 (状态码, 头字典, bytes)
      q    查询字符串（parse_qs 结果，值是列表）
      body JSON 请求体（解析失败或不是 JSON 时为 None）
      req  Req 对象：req.raw 原始字节、req.headers 请求头
    """
    def deco(fn):
        ROUTES[(method, path)] = (fn, need_token)
        return fn
    return deco


class Req:
    def __init__(self, raw, headers):
        self.raw = raw
        self.headers = headers


class H(BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def _read(self):
        if self.headers.get("Content-Length"):
            return self.rfile.read(int(self.headers["Content-Length"]))
        if self.headers.get("Transfer-Encoding", "").lower() == "chunked":
            raw = b""
            while True:
                n = int(self.rfile.readline().strip(), 16)
                if n == 0:
                    self.rfile.readline()
                    break
                raw += self.rfile.read(n)
                self.rfile.readline()
            return raw
        return b""

    def _send(self, res):
        if isinstance(res, tuple):
            code, headers, data = res
        else:
            code, headers, data = 200, {"Content-Type": "application/json; charset=utf-8"}, json.dumps(res, ensure_ascii=False).encode()
        self.send_response(code)
        for k, v in headers.items():
            self.send_header(k, v)
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def _handle(self, method):
        if DELAY:
            time.sleep(DELAY)
        u = urlparse(self.path)
        q = parse_qs(u.query)
        raw = self._read() if method == "POST" else b""
        try:
            body = json.loads(raw) if raw else None
        except Exception:
            body = None
        path = u.path[len("/cgi-bin/"):] if u.path.startswith("/cgi-bin/") else u.path.lstrip("/")
        print(method, self.path, raw.decode("utf-8", "replace") if raw and len(raw) < 2000 else (f"<{len(raw)} bytes>" if raw else ""), file=sys.stderr, flush=True)
        r = ROUTES.get((method, path))
        if r is None:
            # 方法不对但路径存在时，真实服务器多数也是按参数报错，这里统一返回 404 方便发现
            return self._send(err(404, f"mock: unknown api {method} {path}"))
        fn, need_token = r
        if need_token:
            e = check_token(q)
            if e:
                return self._send(e)
        with LOCK:
            res = fn(q, body, Req(raw, self.headers))
        self._send(res)

    def do_GET(self):
        self._handle("GET")

    def do_POST(self):
        self._handle("POST")


# ---------------------------------------------------------------- gettoken
@route("GET", "gettoken", need_token=False)
def gettoken(q, body, req):
    if not q.get("corpid", [""])[0].startswith("ww"):
        return err(40013, "invalid corpid")
    if not q.get("corpsecret", [""])[0]:
        return err(41004, "corpsecret missing")
    if q.get("corpsecret", [""])[0] == "wrong":
        return err(40001, "invalid credential")
    return ok(access_token=new_token(), expires_in=TTL)


def serve():
    port = int(os.environ.get("MOCK_PORT", "18080"))
    ThreadingHTTPServer(("127.0.0.1", port), H).serve_forever()
