"""只让前几个请求变慢，演示「超时后重试一次就好了」（第 31 章失败重发可用）。

环境变量（不设置时本文件什么都不做）：
  MOCK_SLOW_FIRST    前几个请求先等待再返回，例如 1 表示只有第 1 个请求慢
  MOCK_SLOW_SECONDS  这几个请求等待几秒，默认 5

和 core.py 的 MOCK_DELAY 的区别：MOCK_DELAY 让每个请求都慢，重试也会超时；
这里只有前几个慢，重试时已经恢复正常。
"""
import os, threading, time
import core

SLOW_FIRST = int(os.environ.get("MOCK_SLOW_FIRST", "0"))
SLOW_SECONDS = float(os.environ.get("MOCK_SLOW_SECONDS", "5"))

if SLOW_FIRST:
    _count = [0]
    _lock = threading.Lock()
    _orig = core.H._handle

    def _handle(self, method):
        with _lock:
            _count[0] += 1
            slow = _count[0] <= SLOW_FIRST
        if slow:
            time.sleep(SLOW_SECONDS)
        _orig(self, method)

    core.H._handle = _handle
