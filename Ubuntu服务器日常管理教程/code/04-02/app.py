# /opt/shopapp/app.py：一个最小的网站后台程序，只用 Python 自带的模块
import getpass
import os
from http.server import BaseHTTPRequestHandler, HTTPServer

# 端口和运行环境从环境变量读取，读不到就用默认值
PORT = int(os.environ.get("APP_PORT", "8080"))
APP_ENV = os.environ.get("APP_ENV", "development")


class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        body = f"shopapp ok, env={APP_ENV}, user={getpass.getuser()}, cwd={os.getcwd()}\n"
        self.send_response(200)
        self.send_header("Content-Type", "text/plain; charset=utf-8")
        self.end_headers()
        self.wfile.write(body.encode("utf-8"))


print(f"shopapp starting on 127.0.0.1:{PORT}, env={APP_ENV}", flush=True)
HTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
