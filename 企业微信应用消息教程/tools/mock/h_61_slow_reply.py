"""第 26 章：模拟「消息已经投递了，返回却迟迟不到」，演示超时重试造成的重复发送。

环境变量（不设置时本文件什么都不做）：
  MOCK_SLOW_REPLY          前几个 message/send 请求晚回复，例如 1 表示只有第 1 个
  MOCK_SLOW_REPLY_SECONDS  晚几秒回复，默认 3

和 h_11_slow_first.py 的区别：h_11 是先等待、再处理请求（请求还没被处理），
这里是先处理（消息已经投递、日志里已经有 [收到]），再等待、再回复。
程序这时已经超时放弃，再重发一次，服务器就收到了两个同样的请求。
⚠ 真实服务器在网络慢时到底是哪一种情况，程序无从知道，这正是要防重复的原因。
"""
import os, threading, time
import core

SLOW_REPLY = int(os.environ.get("MOCK_SLOW_REPLY", "0"))
SLOW_REPLY_SECONDS = float(os.environ.get("MOCK_SLOW_REPLY_SECONDS", "3"))

if SLOW_REPLY:
    _count = [0]
    _lock = threading.Lock()
    _orig_send = core.H._send

    def _send(self, res):
        slow = False
        if "/message/send" in self.path:
            with _lock:
                _count[0] += 1
                slow = _count[0] <= SLOW_REPLY
        if slow:
            time.sleep(SLOW_REPLY_SECONDS)
        try:
            _orig_send(self, res)
        except (BrokenPipeError, ConnectionResetError):
            # 程序已经超时断开，回复送不到了
            import sys
            print("[回复未送达] 程序已经断开连接（超时）", file=sys.stderr, flush=True)

    core.H._send = _send
