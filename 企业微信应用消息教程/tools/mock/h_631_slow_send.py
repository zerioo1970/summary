"""第 31 章：模拟「消息已经投递了，返回却迟迟不到」，演示超时以后重发。

环境变量（不设置时本文件什么都不做）：
  MOCK_SLOW_SEND          前几个 message/send 请求晚回复，例如 1 表示只有第 1 个
  MOCK_SLOW_SEND_SECONDS  晚几秒回复，默认 15

请求照常处理（消息已经投递，日志里已经有 [收到]），然后等待，再回复。
程序这时已经超时放弃，记成失败；之后重发，服务器就收到两个同样的请求。

和 h_11_slow_first.py 的区别：h_11 对所有请求（包括 gettoken）生效，而且是先等待再处理；
这里只对 message/send 生效，先处理再等待，gettoken 不受影响。
⚠ 真实服务器超时时到底有没有投递，程序无从知道；模拟接口按「已经投递」处理，这是最需要防重复的情况。
"""
import os, sys, threading, time
import core

SLOW_SEND = int(os.environ.get("MOCK_SLOW_SEND", "0") or "0")
SLOW_SEND_SECONDS = float(os.environ.get("MOCK_SLOW_SEND_SECONDS", "15"))

if SLOW_SEND:
    _count = [0]
    _lock = threading.Lock()
    _orig_send = core.H._send

    def _send(self, res):
        slow = False
        if "/message/send" in self.path:
            with _lock:
                _count[0] += 1
                slow = _count[0] <= SLOW_SEND
        if slow:
            print(f"[晚回复] 这个请求已经处理完，{SLOW_SEND_SECONDS:g} 秒后才回复", file=sys.stderr, flush=True)
            time.sleep(SLOW_SEND_SECONDS)
        try:
            _orig_send(self, res)
        except (BrokenPipeError, ConnectionResetError):
            print("[回复未送达] 程序已经断开连接（超时）", file=sys.stderr, flush=True)

    core.H._send = _send
