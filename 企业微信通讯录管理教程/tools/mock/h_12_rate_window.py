"""第 12 章：让 MOCK_RATE_LIMIT 按时间窗口重新计数，演示「45009 以后等一会儿再试」。

core.py 的 MOCK_RATE_LIMIT 是整个运行期间累计计数，超过以后一直返回 45009。
真实服务器按分钟计的限制，被拦截后 60 秒解除（官方「访问频率限制」文档 90312）。

环境变量（不设置时本文件什么都不做）：
  MOCK_RATE_WINDOW  窗口秒数，例如 60。从窗口内第一次调用开始计时，
                    过了这么多秒，计数清零，又可以调用 MOCK_RATE_LIMIT 次
"""
import os, time
import core

WINDOW = float(os.environ.get("MOCK_RATE_WINDOW", "0"))

if core.RATE and WINDOW:
    _start = [None]
    _orig = core.check_token

    def check_token(q):
        now = time.time()
        if _start[0] is None or now - _start[0] >= WINDOW:
            _start[0] = now
            core._calls[0] = 0
        return _orig(q)

    # core.H._handle 按模块全局名字调用 check_token，替换后立即生效
    core.check_token = check_token
