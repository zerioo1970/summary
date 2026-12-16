"""第 21 章：批量删除要演示「超过 200 个分批删」，示例企业只有 5 个人不够用。

环境变量 MOCK_EXTRA_USERS=N 时，启动时额外放进 N 个测试账号 test001、test002……（都在根部门 1，未激活）。
不设这个变量时什么都不做，其他章节的数据不受影响。
"""
import os
from core import STATE

N = int(os.environ.get("MOCK_EXTRA_USERS", "0"))
for i in range(1, N + 1):
    uid = f"test{i:03d}"
    STATE["users"][uid] = {
        "userid": uid, "name": f"测试{i:03d}", "department": [1], "order": [0],
        "position": "", "mobile": f"139{i:08d}", "gender": "0", "email": "", "biz_mail": "",
        "is_leader_in_dept": [0], "direct_leader": [], "avatar": "", "thumb_avatar": "",
        "telephone": "", "alias": "", "address": "", "open_userid": "", "main_department": 1,
        "status": 4, "enable": 1, "extattr": {"attrs": []}, "external_position": "", "qr_code": ""}
    STATE["membership"].append((uid, 1))
