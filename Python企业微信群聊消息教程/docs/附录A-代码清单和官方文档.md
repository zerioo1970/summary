# 附录 A 代码清单和官方文档

## A.1 代码清单

全部代码在仓库的 [`code/wecom-py/`](../code/wecom-py/)（对应你电脑上的 `D:\wecom-py`）和 [`code/answers/`](../code/answers/)（练习答案）。每个文件第一行注释写着它在你电脑上的路径。

| 文件 | 作用 | 章节 |
|---|---|---|
| [`config.py`](../code/wecom-py/config.py) | 企业 ID、Secret、接口前缀、群 ID | 第 4、6 章 |
| [`get_token.py`](../code/wecom-py/get_token.py) | 取 access_token | 第 5 章 |
| [`create_chat.py`](../code/wecom-py/create_chat.py) | 建群 | 第 6 章 |
| [`send_text.py`](../code/wecom-py/send_text.py) | 发文字消息，@人 | 第 7 章 |
| [`send_markdown.py`](../code/wecom-py/send_markdown.py) | 发 markdown 消息 | 第 8 章 |
| [`send_textcard.py`](../code/wecom-py/send_textcard.py) | 发文本卡片 | 第 8 章 |
| [`send_news.py`](../code/wecom-py/send_news.py) | 发图文消息 | 第 8 章 |
| [`send_image.py`](../code/wecom-py/send_image.py) | 上传图片并发送 | 第 9 章 |
| [`get_chat.py`](../code/wecom-py/get_chat.py) | 查群信息 | 第 10 章 |
| [`wecom_chat.py`](../code/wecom-py/wecom_chat.py) | 合成的工具脚本：命令行发送，或被别的程序 import | 第 11 章 |
| [`daily_notice.py`](../code/wecom-py/daily_notice.py) | 每日提醒，演示 import 用法 | 第 11 章 |
| [`run_daily.bat`](../code/wecom-py/run_daily.bat) | 给任务计划程序运行的批处理 | 第 11 章 |

练习答案：

| 文件 | 章节 |
|---|---|
| [`ch05_token_expire.py`](../code/answers/ch05_token_expire.py) | 第 5 章 |
| [`ch06_create_daily_chat.py`](../code/answers/ch06_create_daily_chat.py) | 第 6 章 |
| [`ch07_send_at_all.py`](../code/answers/ch07_send_at_all.py) | 第 7 章 |
| [`ch08_news_two.py`](../code/answers/ch08_news_two.py) | 第 8 章 |
| [`ch09_send_file.py`](../code/answers/ch09_send_file.py) | 第 9 章 |
| [`ch10_check_chat.py`](../code/answers/ch10_check_chat.py) | 第 10 章 |
| [`ch11_disk_alert.py`](../code/answers/ch11_disk_alert.py) | 第 11 章 |

用之前只需要改 `config.py` 里的 `CORP_ID`、`SECRET`、`CHAT_ID`，以及 `create_chat.py` 里的成员 userid。

## A.2 怎样实测的

| 内容 | 怎样测 | 正文里的标注 |
|---|---|---|
| 全部程序的逻辑和请求格式 | 连模拟接口运行（`tools/mock_wecom.py`，按官方文档的格式返回），在 Python 3.10.22、3.11.15、3.14.10 + requests 2.34.2 上都跑通 | 「模拟接口实测」 |
| 真实服务器的报错 | 用假企业 ID、假 access_token 连 `qyapi.weixin.qq.com` | 「✅ 真实服务器」 |
| 真实企业的成功输出、手机上的显示、后台和 Windows 界面操作 | 编写环境里没有真实企业和 Windows，无法测 | 「⚠ 未实机验证」 |

重复实测的方法见 [`tools/README.md`](../tools/README.md)。

## A.3 官方文档

| 文档 | 用在 |
|---|---|
| [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) | 第 5 章 |
| [创建群聊会话](https://developer.work.weixin.qq.com/document/path/90245) | 第 6 章 |
| [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248) | 第 7–9 章 |
| [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) | 第 9 章 |
| [获取群聊会话](https://developer.work.weixin.qq.com/document/path/98914) | 第 10 章 |
| [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913) | 本书没讲：改群名、加人、踢人、换群主 |
| [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) | 第 12 章 |
| [开发前必读](https://developer.work.weixin.qq.com/document/path/90664) | 第 3 章（企业可信IP） |
| [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665) | 第 3 章（企业 ID、Secret） |
