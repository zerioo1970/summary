"""第 41 章：演示「已经禁用的人不再重复禁用」，需要一开始就有被禁用的成员。

环境变量 MOCK_DISABLED_USERS=sunqi,lisi 时，启动时把这些成员设成已禁用（status 2），
并记住禁用前的状态，重新启用时恢复（和 h_20_user.py 的 user/update 一致）。
不设这个变量时什么都不做，其他章节的数据不受影响。
"""
import os
from core import STATE

for uid in filter(None, os.environ.get("MOCK_DISABLED_USERS", "").split(",")):
    u = STATE["users"].get(uid.lower())
    if u and u["status"] != 2:
        u["_status0"] = u["status"]
        u["status"] = 2
        u["enable"] = 0
