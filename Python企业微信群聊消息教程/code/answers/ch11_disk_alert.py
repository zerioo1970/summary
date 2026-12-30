# D:\wecom-py\ch11_disk_alert.py（第 11 章练习答案）
import shutil

import config
from wecom_chat import get_token, send_markdown

DRIVE = "C:\\"      # 要检查的磁盘
LIMIT = 10          # 剩余空间低于百分之几时报警

usage = shutil.disk_usage(DRIVE)            # 返回总空间、已用、剩余，单位字节
free_pct = usage.free * 100 / usage.total
free_gb = usage.free / 1024 ** 3
print(f"{DRIVE} 剩余 {free_pct:.1f}%（{free_gb:.1f} GB）")

if free_pct < LIMIT:
    content = (
        "**磁盘空间告警**\n"
        f"> 磁盘：{DRIVE}\n"
        f"> 剩余：<font color=\"warning\">{free_pct:.1f}%（{free_gb:.1f} GB）</font>"
    )
    send_markdown(get_token(), config.CHAT_ID, content)
    print("已发送告警")
else:
    print("空间充足，不发消息")
