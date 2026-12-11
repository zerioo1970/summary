# webhook-test.py：测试用的"假机器人"，在服务器上执行 python3 webhook-test.py
# 监听 127.0.0.1:9000，收到消息就打印出来，并像企业微信群机器人一样回复 {"errcode":0,"errmsg":"ok"}
# 按 Ctrl+C 退出
import json
from http.server import BaseHTTPRequestHandler, HTTPServer


class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0)))
        try:
            content = json.loads(body)["text"]["content"]
            print("收到告警：\n" + content + "\n" + "-" * 30, flush=True)
            reply = b'{"errcode":0,"errmsg":"ok"}'
        except (ValueError, KeyError):
            print("收到的不是正确的 JSON：", body.decode(errors="replace"), flush=True)
            reply = b'{"errcode":40035,"errmsg":"invalid json"}'
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(reply)

    def log_message(self, *args):  # 不打印每次请求的访问记录
        pass


print("假机器人已启动，等待告警（Ctrl+C 退出）", flush=True)
HTTPServer(("127.0.0.1", 9000), Handler).serve_forever()
