# 附录 A 接口速查表

这个附录把全书用到的 6 个接口列在一起：`gettoken`、`appchat/create`、`appchat/update`、`appchat/get`、`appchat/send`、`media/upload`。写程序时用它查地址、方法、关键参数、限制和在哪一章讲过。`appchat/send` 按 9 种 msgtype 分行，`appchat/update` 按 4 种改法分行，接口本身各算一个。

## A.1 怎样用这张表

- 「地址」都省略了前缀 `https://qyapi.weixin.qq.com/cgi-bin/`。程序里把前缀写在 `HttpClient` 的 `BaseAddress` 里，相对地址开头不带 `/`（第 4 章）。
- 除 `gettoken` 外，地址都要带 `?access_token=ACCESS_TOKEN`。access_token 只能放在地址里，不能放进请求体（第 5 章改坏 3）。
- 「方法」是 GET 时参数全在地址里；是 POST 时请求体是 JSON，用 `PostAsJsonAsync(地址, 匿名对象, json)` 发（第 5 章）。`media/upload` 例外，请求体是 multipart（第 24 章）。
- 「关键参数」只列本书用到的，不含 `access_token`。完整参数以各章「接口原始格式」一节和官方文档为准。
- 「章节」里第一个链接是详细讲这个接口的那一章，后面是另外用到它的章节。
- 所有接口都要满足两条前提：用「群通知助手」这个自建应用的 Secret 取 token，应用可见范围是根部门（[第 2 章](ch02-app-and-visibility.md)）；电脑的公网 IP 在这个应用的企业可信IP里（[第 3 章](ch03-trusted-ip.md)）。
- 官方文档链接后面的内容都是转述，以官方页面为准。

## A.2 凭证

| 地址 | 方法 | 用途 | 关键参数 | 限制 | 章节 | 官方文档 |
|---|---|---|---|---|---|---|
| `gettoken` | GET | 用企业 ID 和 Secret 换 access_token | `corpid`、`corpsecret`（参数名不是 `secret`） | 有效期 7200 秒；token 最长 512 字节；不要每调一个接口都取一次；Secret 错误多次会让同一 IP 被禁用一小时（45009 的帮助） | [第 4 章](ch04-access-token.md)；连通测试见 [第 1 章](ch01-what-is-appchat.md)，企业 ID 和 Secret 见 [第 2 章](ch02-app-and-visibility.md)，查 from ip 见 [第 3 章](ch03-trusted-ip.md)；第 4 章起每个程序开头都调一次 | [91039](https://developer.work.weixin.qq.com/document/path/91039) |

## A.3 建群和查群

| 地址 | 方法 | 用途 | 关键参数 | 限制 | 章节 | 官方文档 |
|---|---|---|---|---|---|---|
| `appchat/create` | POST | 建群，返回 chatid（只返回这一次） | `userlist` 必填，2～2000 人；`name` 最多 50 个 utf8 字符，超过截断；`owner` 不写时随机选一人，要写进 `userlist`；`chatid` 可选，只能用 0-9a-zA-Z，最长 32 个字符，不能重复 | 只允许自建应用、可见范围是根部门；每个企业每天最多建 1000 个群；群人数不超过后台设置的上限，最大 2000 人（含应用） | [第 7 章](ch07-create-chat.md)；指定 chatid 见 [第 8 章](ch08-custom-chatid.md)，存库见 [第 9 章](ch09-save-chatid.md)，建群后马上发消息见 [第 10 章](ch10-chat-not-shown.md)；演示见 [第 5 章](ch05-post-json.md)、[第 6 章](ch06-check-errcode.md) | [90245](https://developer.work.weixin.qq.com/document/path/90245) |
| `appchat/get` | GET | 按 chatid 查群名、群主、成员、群类型 | `chatid`（在地址里） | 只能查本应用建的群。返回的字段都在 `chat_info` 这一层里；`chat_type` 0 普通群、1 课程群 | [第 11 章](ch11-get-chat.md)；盘点全部群见 [第 12 章](ch12-list-all-chats.md)；改完确认见 [第 13](ch13-add-members.md)、[14](ch14-remove-members.md)、[15](ch15-rename-chat.md)、[16](ch16-change-owner.md)、[17](ch17-sync-members.md)、[18](ch18-retire-chat.md) 章；取群人数算等待时间见 [第 29 章](ch29-send-limits.md) | [98914](https://developer.work.weixin.qq.com/document/path/98914) |

## A.4 改群：`appchat/update`

四种改法是同一个接口，可以在一次调用里同时写几个字段。不传的字段不变。返回只有 errcode 和 errmsg，改完的结果要再调 `appchat/get` 看。

| 改法 | 方法 | 关键参数 | 限制 | 章节 | 官方文档 |
|---|---|---|---|---|---|
| 加人 | POST | `chatid`、`add_user_list`（数组） | 只能改本应用建的群；加完不超过 2000 人；每个企业每小时最多改 1000 次（所有群加起来，一次调用算一次） | [第 13 章](ch13-add-members.md)；[第 17 章](ch17-sync-members.md) | [98913](https://developer.work.weixin.qq.com/document/path/98913) |
| 移出 | POST | `chatid`、`del_user_list`（数组） | 名单里有群主时必须同时传 `owner`；文档没写改群的人数下限 | [第 14 章](ch14-remove-members.md)；[第 17](ch17-sync-members.md)、[18](ch18-retire-chat.md) 章 | 同上 |
| 改群名 | POST | `chatid`、`name` | 最多 50 个 utf8 字符，超过截断，不报错；不改就不要传 | [第 15 章](ch15-rename-chat.md)；[第 18 章](ch18-retire-chat.md)；演示见 [第 5 章](ch05-post-json.md)练习 2 | 同上 |
| 换群主 | POST | `chatid`、`owner` | 新群主要在（改完以后的）群里；不改就不要传 | [第 16 章](ch16-change-owner.md)；[第 17 章](ch17-sync-members.md) | 同上 |

接口不能解散群，也没有「列出全部群」的接口（[第 18 章](ch18-retire-chat.md)、[第 12 章](ch12-list-all-chats.md)）。

## A.5 发消息：`appchat/send` 的 9 种 msgtype

地址都是 `appchat/send`，方法都是 POST。请求体外层都有 `chatid`、`msgtype`，再加一个和 msgtype **同名**的对象。返回只有 errcode 和 errmsg，没有消息 ID。

公共限制（[90248](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述）：只允许自建应用、可见范围是根部门；chatid 必须是本应用建的群；每个企业每分钟最多 2 万人次（100 人的群发一条算 100 人次），每小时另有上限；每个成员每分钟最多收同一应用 200 条、每天 1 万条，超出的消息被丢弃，接口**不报错**（[第 29 章](ch29-send-limits.md)）。

| msgtype | 用途 | 关键参数 | 限制 | 章节 |
|---|---|---|---|---|
| `text` | 文本 | `text.content`；`safe` 0/1 | content 最长 2048 **字节**（汉字 3 字节）；换行写 `\n` | [第 19 章](ch19-send-text.md)；第一次出现在 [第 10 章](ch10-chat-not-shown.md)；[第 16](ch16-change-owner.md)、[18](ch18-retire-chat.md)、[25](ch25-send-image.md)、[29](ch29-send-limits.md)、[30](ch30-notice-to-chats.md) 章 |
| `text` + @ | @ 某人或所有人 | `text.mentioned_list`（账号数组，`"@all"` 表示所有人）；正文里写 `<@userid>` | `<@userid>` 要客户端 5.0.6 及以上；填姓名、不在群里的人都不会提醒，接口照样返回 0 | [第 20 章](ch20-mention.md) |
| `markdown` | 带格式的文字 | `markdown.content` | 2048 字节，标记符号也算；只支持子集；没有 `mentioned_list`；官方示例里没有 `safe` | [第 21 章](ch21-send-markdown.md)；[第 30](ch30-notice-to-chats.md)、[31](ch31-scheduled-task.md) 章 |
| `textcard` | 文本卡片，点开跳网页 | `textcard.title`、`description`、`url` 必填；`btntxt` 可选；`safe` | title 128 字节、description 512 字节、btntxt 4 个字，超过都截断不报错 | [第 22 章](ch22-send-textcard.md) |
| `news` | 图文（链接） | `news.articles[]`：`title`、`url` 必填，`description`、`picurl` 可选；`safe` | 1～8 条；title 128 字节、description 512 字节截断；picurl 支持 JPG、PNG | [第 23 章](ch23-send-news.md) |
| `image` | 图片 | `image.media_id`；`safe` | 先用 `media/upload` 以 `type=image` 上传；`image` 里只有 media_id | [第 25 章](ch25-send-image.md) |
| `file` | 文件、保密文件 | `file.media_id`；`safe`（和 `file` 同级） | 先以 `type=file` 上传；群里显示的文件名由上传时的 filename 决定；`safe = 1` 只支持 14 种格式 | [第 26 章](ch26-send-file.md) |
| `voice` | 语音 | `voice.media_id` | 先以 `type=voice` 上传 AMR；官方示例里没有 `safe` | [第 27 章](ch27-send-voice-video.md) |
| `video` | 视频 | `video.media_id`、`title`、`description`；`safe` | 先以 `type=video` 上传 MP4；title 128 字节、description 512 字节截断 | [第 27 章](ch27-send-voice-video.md) |
| `mpnews` | 图文（正文存在企业微信里） | `mpnews.articles[]`：`title`、`thumb_media_id`、`content` 必填，`author`、`content_source_url`、`digest` 可选；`safe` | 1～8 篇；content 不超过 666K 字节；author 64 字节（全局错误码里超长是 45032，⚠ 未实测）；title 128、digest 512 字节截断；封面要先上传 | [第 28 章](ch28-send-mpnews.md) |

表里 `text` 占两行，是因为第 19、20 章分别讲；msgtype 一共 9 种：text、image、voice、video、file、textcard、news、mpnews、markdown。

## A.6 上传：`media/upload`

| 地址 | 方法 | 用途 | 关键参数 | 限制 | 章节 | 官方文档 |
|---|---|---|---|---|---|---|
| `media/upload` | POST（multipart/form-data） | 上传临时素材，换 media_id | 地址上的 `type`：image、voice、video、file；请求体里文件那一部分的名字必须是 `media`，头里带 `filename` | 文件必须大于 5 字节；image 10MB（JPG、PNG），voice 2MB（AMR，不超过 60 秒），video 10MB（MP4），file 20MB；media_id 3 天有效；成功时 errmsg 是空字符串；全局错误码 45001 写的是图片、音频不可超过 5M，和上传文档的 10MB、2MB 不一致（第 24、27 章） | [第 24 章](ch24-upload-media.md)；图片 [第 25 章](ch25-send-image.md)，中文文件名 [第 26 章](ch26-send-file.md)，语音视频 [第 27 章](ch27-send-voice-video.md)，mpnews 封面 [第 28 章](ch28-send-mpnews.md) | [90253](https://developer.work.weixin.qq.com/document/path/90253) |

## A.7 我要做 X，看第几章

| 我要做 | 看 | 用到的接口 |
|---|---|---|
| 先弄清群聊会话和群机器人、客户群的区别 | [第 1 章](ch01-what-is-appchat.md) | 无 |
| 建应用、拿 Secret、设可见范围 | [第 2 章](ch02-app-and-visibility.md) | 无（后台操作） |
| 解决 60020，配可信 IP | [第 3 章](ch03-trusted-ip.md) | `gettoken`（查 from ip） |
| 取 access_token | [第 4 章](ch04-access-token.md) | `gettoken` |
| 发 POST、读 JSON、中文不转义 | [第 5 章](ch05-post-json.md) | `appchat/create` 做演示 |
| 判断调用有没有出错 | [第 6 章](ch06-check-errcode.md)；[附录 B](appendix-b-errcodes.md)、[附录 C](appendix-c-debugging.md) | 任意 |
| 建一个群 | [第 7 章](ch07-create-chat.md) | `appchat/create` |
| 按自己的编号定 chatid，防止重复建群 | [第 8 章](ch08-custom-chatid.md) | `appchat/create` |
| 把 chatid 存进 SQL Server | [第 9 章](ch09-save-chatid.md) | `appchat/create` |
| 同事说看不到新建的群 | [第 10 章](ch10-chat-not-shown.md) | `appchat/create`、`appchat/send` |
| 查一个群的群名、群主、成员 | [第 11 章](ch11-get-chat.md) | `appchat/get` |
| 列出程序建过的全部群，找出查不到的 | [第 12 章](ch12-list-all-chats.md) | `appchat/get` |
| 往群里加人 | [第 13 章](ch13-add-members.md) | `appchat/update` |
| 把人移出群、处理离职员工 | [第 14 章](ch14-remove-members.md) | `appchat/update` |
| 改群名 | [第 15 章](ch15-rename-chat.md) | `appchat/update` |
| 换群主，或者让群主离开 | [第 16 章](ch16-change-owner.md) | `appchat/update` |
| 按数据库名单一次同步群成员 | [第 17 章](ch17-sync-members.md) | `appchat/get`、`appchat/update` |
| 群不用了（接口不能解散） | [第 18 章](ch18-retire-chat.md) | `appchat/update`、`appchat/send` |
| 发文字通知 | [第 19 章](ch19-send-text.md) | `appchat/send` text |
| @ 某个人或所有人 | [第 20 章](ch20-mention.md) | `appchat/send` text |
| 发加粗、带颜色的通知 | [第 21 章](ch21-send-markdown.md) | `appchat/send` markdown |
| 发一张点开能跳到网页的卡片 | [第 22 章](ch22-send-textcard.md) | `appchat/send` textcard |
| 发多条带图的新闻链接 | [第 23 章](ch23-send-news.md) | `appchat/send` news |
| 上传本地文件拿 media_id | [第 24 章](ch24-upload-media.md) | `media/upload` |
| 发截图、报表图片 | [第 25 章](ch25-send-image.md) | `media/upload`、`appchat/send` image |
| 发 Excel、PDF，或者不许转发的保密文件 | [第 26 章](ch26-send-file.md) | `media/upload`、`appchat/send` file |
| 发语音、视频 | [第 27 章](ch27-send-voice-video.md) | `media/upload`、`appchat/send` voice、video |
| 发一篇正文较长、带排版的文章 | [第 28 章](ch28-send-mpnews.md) | `media/upload`、`appchat/send` mpnews |
| 批量发消息不被限制、不被丢弃 | [第 29 章](ch29-send-limits.md) | `appchat/get`、`appchat/send` |
| 业务系统写通知表，程序发到对应的群并记录 | [第 30 章](ch30-notice-to-chats.md) | `appchat/send` |
| 每天定时自动发 | [第 31 章](ch31-scheduled-task.md) | `appchat/send` |
| 在自己电脑上跑模拟接口练习 | [附录 C](appendix-c-debugging.md) C.5 | 全部 |

---

[返回目录](../README.md)
