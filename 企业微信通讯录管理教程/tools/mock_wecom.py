"""模拟企业微信服务端接口，用来实测教程代码的逻辑（成功路径、分页等）。

只模拟教程用到的接口，返回格式按官方文档。真实服务器的报错另外用假 corpid/token 实测。
运行：python3 mock_wecom.py [端口]，默认 18080。
"""
import hashlib, json, sys
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlparse, parse_qs

TOKEN = "MOCK_ACCESS_TOKEN_0123456789"

# 第 13 章用的数据：5 个人，张三在部门 1、2，赵六在部门 3、4，所以共 7 条记录
DEPT_USER = [
    {"userid": "zhangsan", "department": 1},
    {"userid": "lisi", "department": 2},
    {"userid": "zhangsan", "department": 2},
    {"userid": "wangwu", "department": 3},
    {"userid": "zhaoliu", "department": 3},
    {"userid": "zhaoliu", "department": 4},
    {"userid": "sunqi", "department": 1},
]


def cursor_of(offset):
    # 真实游标是一串看不出含义的字符，这里用哈希模拟
    return hashlib.md5(f"cursor-{offset}".encode()).hexdigest()[:16]


CURSORS = {cursor_of(i): i for i in range(1, len(DEPT_USER) + 1)}


def err(code, msg):
    return {"errcode": code, "errmsg": f"{msg}, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e={code}"}


class H(BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def send(self, obj):
        b = json.dumps(obj, ensure_ascii=False).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(b)))
        self.end_headers()
        self.wfile.write(b)

    def body(self):
        # .NET 的 PostAsJsonAsync 用分块传输（没有 Content-Length），两种都要能读
        if self.headers.get("Content-Length"):
            raw = self.rfile.read(int(self.headers["Content-Length"]))
        else:
            raw = b""
            while True:
                n = int(self.rfile.readline().strip(), 16)
                if n == 0:
                    self.rfile.readline()
                    break
                raw += self.rfile.read(n)
                self.rfile.readline()
        print("POST", self.path, raw.decode(), file=sys.stderr, flush=True)
        return json.loads(raw or b"{}")

    def token_error(self, q):
        if "access_token" not in q:
            return err(41001, "access_token missing")
        if q["access_token"][0] != TOKEN:
            return err(40014, "invalid access_token")
        return None

    def do_GET(self):
        u = urlparse(self.path)
        q = parse_qs(u.query)
        print("GET", self.path, file=sys.stderr, flush=True)
        if u.path.endswith("/gettoken"):
            if not q.get("corpid", [""])[0].startswith("ww"):
                return self.send(err(40013, "invalid corpid"))
            return self.send({"errcode": 0, "errmsg": "ok", "access_token": TOKEN, "expires_in": 7200})
        self.send(err(404, "mock: unknown api"))

    def do_POST(self):
        u = urlparse(self.path)
        q = parse_qs(u.query)
        b = self.body()
        e = self.token_error(q)
        if u.path.endswith("/user/list_id"):
            if e:
                if e["errcode"] == 41001:
                    e["dept_user"] = []      # 真实服务器缺 token 时也会带一个空的 dept_user
                return self.send(e)
            limit = int(b.get("limit", 10000))
            start = CURSORS.get(b.get("cursor", ""), 0)
            end = min(start + limit, len(DEPT_USER))
            nxt = cursor_of(end) if end < len(DEPT_USER) else ""
            return self.send({"errcode": 0, "errmsg": "ok", "next_cursor": nxt, "dept_user": DEPT_USER[start:end]})
        self.send(e or err(404, "mock: unknown api"))


port = int(sys.argv[1]) if len(sys.argv) > 1 else 18080
HTTPServer(("127.0.0.1", port), H).serve_forever()
