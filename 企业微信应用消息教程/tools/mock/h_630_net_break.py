"""第 30 章：模拟「发到一半网络断了」。

环境变量（不设置时本文件什么都不做）：
  MOCK_NET_BREAK_AFTER  前 N 个 message/send 请求正常处理，从第 N+1 个起，
                        收到请求后不处理、不回复，直接断开连接（例如 1 表示只有第 1 条发得出去）

gettoken 不受影响，所以程序能取到 token，发到第 N+1 条时 HttpClient 抛 HttpRequestException。
和 core.py 的 MOCK_DELAY 的区别：MOCK_DELAY 让每个请求（包括 gettoken）都变慢；
这里是先正常、中途断开，正好对应「取到 token 以后网络断了」。
"""
import os, sys, threading
import core

BREAK_AFTER = os.environ.get("MOCK_NET_BREAK_AFTER")

if BREAK_AFTER is not None and BREAK_AFTER != "":
    _limit = int(BREAK_AFTER)
    _count = [0]
    _lock = threading.Lock()
    _orig = core.H._handle

    def _handle(self, method):
        if method == "POST" and "/message/send" in self.path:
            with _lock:
                _count[0] += 1
                broken = _count[0] > _limit
            if broken:
                self._read()                  # 读掉请求体，再断开
                self.close_connection = True
                print(f"[断网] 第 {_count[0]} 个 message/send 请求：不处理、不回复，直接断开连接",
                      file=sys.stderr, flush=True)
                return
        _orig(self, method)

    core.H._handle = _handle
