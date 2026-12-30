# D:\wecom-py\daily_notice.py
# 每天早上由任务计划程序运行，往群里发一条日报提醒（第 11 章）
import datetime

import config
from wecom_chat import get_token, send_markdown

today = datetime.date.today()
content = (
    f"**每日提醒 {today:%Y-%m-%d}**\n"
    "> 请在 <font color=\"warning\">17:00</font> 前提交工作日报"
)
send_markdown(get_token(), config.CHAT_ID, content)
print(f"{datetime.datetime.now():%Y-%m-%d %H:%M:%S} 已发送")
