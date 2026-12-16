# 附录 B 错误码速查

这个附录把全书各章「出错了怎么办」「改坏一处试试」「⚠ 踩坑警告」里出现过的错误汇总到一处。拿到一个 errcode、一个异常或一个看不懂的现象时，用它查含义、常见原因、处理办法和哪几章讲过。

## B.1 怎样用这张表

- 先看错误属于哪一类，再到对应的小节找：

| 你看到的 | 去哪一节 |
|---|---|
| errcode 是 40013、40014、41001、48002、60020 这类 | B.2 凭证和权限 |
| errcode 是 86 开头的五位数 | B.3 群聊会话 |
| 发消息时报 40008、44004、45002、40035 等 | B.4 消息内容 |
| 上传文件时报 40004、40005、40006、44001、45001 | B.5 素材上传 |
| 45009、45033，或者返回 0 但消息没收到 | B.6 频率 |
| -1，或者模拟接口返回 errcode 404 | B.7 本书程序和模拟接口自己的码 |
| 没有 errcode：HTTP 301、404，`HttpRequestException`、`JsonException` 等 | B.8 网络和 HTTP |
| `SqlException` 和其他数据库错误 | B.9 数据库 |
| 编译报错、任务计划程序的结果码 | B.10 编译和运行 |

- 「官方含义」按官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 转述（2026-12 用 `tools/doc.py 90313` 抓取核对，内容已转述）。各章的说法和官方有出入的地方，在「常见原因」里写明，以官方为准。
- 「实测状态」照各章原样汇总，没有升级：
  - **✅ 真实服务器**：至少有一章用假企业 ID、假 access_token 在真实服务器上实测过；
  - **模拟接口**：在本书的模拟接口上演示过。模拟接口按全局错误码返回，真实服务器在这种情况下返回哪个码 ⚠ 未实测；
  - **⚠ 未实测**：没有一章实测过，含义取自全局错误码文档；
  - 数据库、编译类的写「沙箱实测」或「⚠ 未实测」，和第 9、12、30、31 章一致。
- 模拟接口的 errmsg 是按含义写的英文，真实服务器的原文以你看到的为准。程序只按 errcode 的数字判断，不按 errmsg 的文字判断（[第 6 章](ch06-check-errcode.md)）。
- 同一个码各章说法不完全一样时，「章节」列把相关章节都列上，第一个是讲得最详细的。

## B.2 凭证和权限

| errcode | 官方含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| 40013 | 不合法的 CorpID | 企业 ID 填错、少复制、多了空格；拿成了公众号的 AppID。本书示例企业 ID 是假的，连真实服务器时每个程序都停在这一步 | 到管理后台「我的企业」→「企业信息」最下方重新复制。改配置，不要循环重试 | [2](ch02-app-and-visibility.md)、[4](ch04-access-token.md)、[6](ch06-check-errcode.md)、[7](ch07-create-chat.md)～[13](ch13-add-members.md)、[17](ch17-sync-members.md)、[18](ch18-retire-chat.md)、[19](ch19-send-text.md)、[24](ch24-upload-media.md)、[31](ch31-scheduled-task.md) 等 | ✅ 真实服务器 |
| 40001 | 不合法的 secret 参数 | Secret 复制错、带了空格或换行、复制成别的应用的、Secret 被重置过；应用已停用 | 回应用详情页重新查看并完整复制；确认应用是启用状态 | [2](ch02-app-and-visibility.md)、[4](ch04-access-token.md)、[6](ch06-check-errcode.md)、[31](ch31-scheduled-task.md) | 模拟接口（第 4 章，Secret 写 `wrong`）；⚠ 真实服务器未实测 |
| 40091 | secret 不合法，可能用了别的企业的 secret | 企业 ID 和 Secret 不是同一个企业的 | 两者从同一个企业的后台复制 | [2](ch02-app-and-visibility.md) | ⚠ 未实测 |
| 41002 | 缺少 corpid 参数 | 地址里没有 `corpid=`，或参数名拼错 | 检查 `?corpid=` | [2](ch02-app-and-visibility.md)、[4](ch04-access-token.md) | ✅ 真实服务器（第 2 章 curl） |
| 41004 | 缺少 secret 参数 | 参数名拼错（是 `corpsecret`），或 Secret 是空字符串。第 3 章故意不带参数调 `gettoken`，从返回里读 from ip | 检查 `corpsecret=` 的拼写和变量值 | [2](ch02-app-and-visibility.md)、[3](ch03-trusted-ip.md)、[4](ch04-access-token.md) | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | token 复制少了、拿 Secret 当 token、已失效。带假 token 时，`appchat/` 下拼错的接口名也返回它，不返回 404；不带参数、GET 换成 POST 也一样 | 重新调 `gettoken`；先确认取 token 那一步 errcode 是 0；地址对照官方文档逐字检查 | [1](ch01-what-is-appchat.md)、[3](ch03-trusted-ip.md)、[5](ch05-post-json.md)、[7](ch07-create-chat.md)、[10](ch10-chat-not-shown.md)、[11](ch11-get-chat.md)、[13](ch13-add-members.md)、[18](ch18-retire-chat.md)～[30](ch30-notice-to-chats.md) 等 | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数。token 要拼在地址里，不能放进请求体 | `?access_token=` 漏了或拼错；**取 token 那一步失败了没发现，token 是 null**，拼出来的是 `access_token=`（第 6 章：真正的原因在上一步） | 取 token 后先判断 errcode；检查地址拼写 | [1](ch01-what-is-appchat.md)、[4](ch04-access-token.md)、[5](ch05-post-json.md)、[6](ch06-check-errcode.md)、[7](ch07-create-chat.md)、[10](ch10-chat-not-shown.md)、[11](ch11-get-chat.md)、[13](ch13-add-members.md)、[19](ch19-send-text.md)～[29](ch29-send-limits.md) 等 | ✅ 真实服务器 |
| 42001 | access_token 已过期，需要重新获取 | 程序运行超过 7200 秒还在用开头取的 token | 重新调 `gettoken`。本书的程序每次运行都重新取，一般碰不到 | [4](ch04-access-token.md)、[6](ch06-check-errcode.md)、[30](ch30-notice-to-chats.md) | ⚠ 未实测（模拟接口有 `MOCK_TOKEN_TTL` 开关，各章没有演示，见附录 C） |
| 48002 | API 接口无权限调用。帮助里写明：群聊会话接口只支持自建应用调用，且可见范围要设为根部门 | 自建应用的可见范围不是根部门；用了通讯录同步的 Secret；用了别的应用的 Secret | 可见范围改成根部门；换成「群通知助手」的 Secret | [2](ch02-app-and-visibility.md)、[6](ch06-check-errcode.md)、[7](ch07-create-chat.md)、[11](ch11-get-chat.md)、[13](ch13-add-members.md) | 模拟接口（第 2、6 章，`MOCK_NOT_ROOT=1`）；⚠ 真实服务器未实测 |
| 60020 | 不安全的访问 IP。自建应用要把本企业服务器 IP 配到应用的「企业可信IP」，配完 1 分钟后生效 | 公网 IP 没加；加的是 `192.168.x.x` 内网 IP；加到了别的应用；刚加还没生效；家庭宽带 IP 变了；放到服务器上运行，服务器的出口 IP 没加 | 把 errmsg 里 `from ip` 后面的 IP 加进「群通知助手」的可信 IP，等 1 分钟 | [3](ch03-trusted-ip.md)、[2](ch02-app-and-visibility.md)、[6](ch06-check-errcode.md)、[24](ch24-upload-media.md)、[31](ch31-scheduled-task.md) | 模拟接口（第 3、6 章，`MOCK_BLOCK_IP=1`）；⚠ 真实服务器未实测 |

## B.3 群聊会话 86xxx

86xxx 要真实企业带有效 token 才会出现。带假 token 时服务器先查凭证，直接返回 40014，看不到这一段（[第 11 章](ch11-get-chat.md)）。所以这一节没有 ✅。

| errcode | 官方含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| 86001 | 参数 chatid 不合法 | chatid 里有横线、下划线、空格、中文，或是空字符串；从 Excel 复制带了不可见空格 | 只用 0-9a-zA-Z；建群前用 `^[0-9a-zA-Z]{1,32}$` 检查，读进来先 `Trim()` | [8](ch08-custom-chatid.md)、[6](ch06-check-errcode.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86003 | 参数 chatid 不存在 | chatid 抄错、大小写不对、多了空格（`nchar` 列补空格）；建群其实失败了却接着发消息；表里录错 | 从数据库原样取 chatid 并 `Trim()`；每次调用后检查 errcode。全局错误码另有 40050「chatid不存在」，真实服务器返回哪一个 ⚠ 未实测 | [10](ch10-chat-not-shown.md)、[11](ch11-get-chat.md)、[12](ch12-list-all-chats.md)、[13](ch13-add-members.md)、[15](ch15-rename-chat.md)、[17](ch17-sync-members.md)、[18](ch18-retire-chat.md)、[19](ch19-send-text.md)、[25](ch25-send-image.md)、[30](ch30-notice-to-chats.md) | 模拟接口（第 10～19、30 章）；⚠ 真实服务器未实测（第 25 章标 ⚠ 未实测） |
| 86004 | 参数 群名不合法 | 什么样的群名不合法文档没写；空群名是否报它 ⚠ 未核实 | 换个群名；发之前检查 `IsNullOrWhiteSpace` | [15](ch15-rename-chat.md)、[6](ch06-check-errcode.md) | ⚠ 未实测 |
| 86005 | 参数 群主不合法 | `del_user_list` 里有群主却没传 `owner`；新群主不在群里；账号拼错；同步时新群主不在同步后的名单里 | 移出群主时同一次调用传新群主；先 `appchat/get` 确认新群主在群里 | [16](ch16-change-owner.md)、[14](ch14-remove-members.md)、[15](ch15-rename-chat.md)、[17](ch17-sync-members.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86006 | 群成员数过多或过少 | 建群时 userlist 少于 2 人或多于 2000 人；加人后超过 2000 人；超过后台设置的群人数上限（这种情况的错误码 ⚠ 未核实） | 至少 2 个账号；人多时分几个群 | [7](ch07-create-chat.md)、[6](ch06-check-errcode.md)、[13](ch13-add-members.md) | 模拟接口（第 6、7 章建群）；⚠ 真实服务器未实测（第 13 章加人超 2000 标 ⚠ 未实测） |
| 86007 | 不合法的群成员 | 账号拼错；写的是姓名或手机号；离职了、不在通讯录里。一个账号错，模拟接口上整次调用失败 | 逐个核对账号（userid）；改正后整批重发。真实服务器返回 86007、40031 还是 60111 ⚠ 未实测（第 13 章） | [7](ch07-create-chat.md)、[13](ch13-add-members.md)、[14](ch14-remove-members.md)、[17](ch17-sync-members.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86008 | 非法操作非自己创建的群：chatid 代表的群必须是本应用建的 | 群是别的应用建的（模拟接口里的 `other001`）；用了另一个自建应用的 Secret；群表里误登记了别的群 | 用建群的那个应用的 Secret；确实不是本应用的群就在表里停用 | [11](ch11-get-chat.md)、[10](ch10-chat-not-shown.md)、[12](ch12-list-all-chats.md)、[13](ch13-add-members.md)、[15](ch15-rename-chat.md)、[17](ch17-sync-members.md)、[18](ch18-retire-chat.md)、[19](ch19-send-text.md)、[25](ch25-send-image.md)、[30](ch30-notice-to-chats.md) | 模拟接口；⚠ 真实服务器未实测（第 25 章标 ⚠ 未实测） |
| 86101 | 仅群主才有操作权限 | 全局错误码里有，会不会出现在群聊会话接口文档没写 | ⚠ 未核实 | [18](ch18-retire-chat.md) | ⚠ 未实测 |
| 86201 | 参数 需要 chatid | 地址或请求体里没有 `chatid`；写成了 `chatId`（模拟接口区分大小写，真实服务器 ⚠ 未实测） | 照文档写全小写的 `chatid` | [11](ch11-get-chat.md)、[13](ch13-add-members.md)、[6](ch06-check-errcode.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86203 | 参数 需要群主 | 移出群主没传 `owner` 时，真实服务器可能用这个码（模拟接口用 86005） | 传 `owner` | [16](ch16-change-owner.md) | ⚠ 未实测 |
| 86204 | 参数 需要群成员 | 建群没写 userlist；字段名写成 `userList`、`UserList`；数组写成了字符串 | 字段名照抄文档全小写；数组用 `new[] { … }` | [7](ch07-create-chat.md)、[5](ch05-post-json.md)、[6](ch06-check-errcode.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86205 | 参数 字符串 chatid 过长 | chatid 超过 32 个字符 | 缩短前缀或编号 | [8](ch08-custom-chatid.md)、[6](ch06-check-errcode.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86206 | 参数 数字 chatid 过大 | 可能是用了纯数字的 chatid（触发条件 ⚠ 未核实，模拟接口没有实现） | chatid 用字母开头 | [8](ch08-custom-chatid.md) | ⚠ 未实测 |
| 86207 | 群主不在群成员列表 | 建群时只写了 owner，没把群主写进 userlist；换群主时新群主不在群里，真实服务器可能用这个码（模拟接口用 86005） | 群主也写进 userlist；换群主前先确认他在群里 | [7](ch07-create-chat.md)、[16](ch16-change-owner.md)、[6](ch06-check-errcode.md) | 模拟接口（第 7 章建群）；⚠ 真实服务器未实测（第 16 章标 ⚠ 未实测） |
| 86215 | 会话ID已经存在 | 自己指定的 chatid 建过群了；程序运行了两次；测试时占用了正式编号 | 确认是不是同一个群：是就当「群已经有了」处理（第 8 章练习 2），表里没有就补录；不是就换 chatid | [8](ch08-custom-chatid.md)、[9](ch09-save-chatid.md)、[10](ch10-chat-not-shown.md) | 模拟接口；⚠ 真实服务器未实测 |
| 86216 | 存在非法会话成员ID。帮助里写的两种情况：添加时成员不在通讯录；删除时成员不在会话中 | 移出一个不在群里的人；加一个通讯录里没有的人（模拟接口在这种情况下返回 86007） | 移出前先 `appchat/get`，只移出在群里的人 | [14](ch14-remove-members.md)、[6](ch06-check-errcode.md) | ⚠ 未实测 |
| 86226 | 指定的课程群群主没有课程群创建权限 | 只出现在课程群 | 本书不涉及 | [16](ch16-change-owner.md) | ⚠ 未实测 |
| 86227 | 调用课程群 API 接口的企业不是高等教育行业 | 只和课程群有关，第 11 章解释 `chat_type` 时提到 | 本书不涉及 | [11](ch11-get-chat.md) | ⚠ 未实测 |
| 49008 | 群已经解散：群主已经解散群聊 | 群主在手机上解散了群。哪些接口会返回它，文档没写 | 在表里停用这个群（第 18 章） | [18](ch18-retire-chat.md) | ⚠ 未实测，取自全局错误码 |
| 40050 | chatid 不存在：会话要先创建，才能修改或发起聊天 | 和 86003 是同一种情况，真实服务器返回哪一个 ⚠ 未实测 | 同 86003 | [10](ch10-chat-not-shown.md)、[11](ch11-get-chat.md) | ⚠ 未实测 |
| 40031 | 不合法的 UserID 列表：检查拼写、是否都在应用可见范围内 | 第 13 章列出的候选码之一：账号不存在时真实服务器可能返回它 | 核对账号 | [13](ch13-add-members.md) | ⚠ 未实测 |
| 60111 | UserID 不存在。帮助列出的原因有成员已退出企业、被企业删除、不在可见范围 | 第 13、14 章列出的候选码之一：账号不存在、员工已删除时可能返回它 | 先处理群（换群主、移出），再删通讯录账号（第 14 章） | [13](ch13-add-members.md)、[14](ch14-remove-members.md) | ⚠ 未实测 |

还有几种「返回 0 却没达到目的」的情况，没有错误码，列在这里：

| 现象 | 原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|
| update 返回 0，人没加进去、没移出去 | 字段名写成了 `addUserList`、`add_userlist`、`delUserList`，接口当成没传 | 字段名从文档复制；改完用 `appchat/get` 确认 | [13](ch13-add-members.md)、[14](ch14-remove-members.md) | 模拟接口 |
| update 返回 0，群里只剩 1 个人 | 文档没写改群的人数下限，模拟接口不拦 | 移出前在本地算剩余人数 | [14](ch14-remove-members.md) | 模拟接口 |
| update 返回 0，群名被清空或少了一截 | 传了空字符串；超过 50 个字被截断 | 发之前检查；写库用 `appchat/get` 读回来的值 | [15](ch15-rename-chat.md) | 模拟接口 |
| update 返回 0，群主变成了别人 | 只想移出普通成员，却顺手传了 `owner` | 要离开的人不是群主时不传 `owner` | [16](ch16-change-owner.md) | 模拟接口 |
| 建群成功，成员手机上看不到群 | 旧版本客户端不显示没有消息的群 | 建群后马上发一条消息 | [10](ch10-chat-not-shown.md) | ⚠ 未实机验证 |

## B.4 消息内容

| errcode | 官方含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| 40008 | 不合法的 msgtype 参数 | msgtype 拼错。它只是字符串，编译器不检查 | 对照 9 种类型：text、image、voice、video、file、textcard、news、mpnews、markdown | [19](ch19-send-text.md)、[6](ch06-check-errcode.md) | 模拟接口；⚠ 真实服务器未实测 |
| 44004 | 文本消息 content 参数为空 | text 或 markdown 的 content 是空字符串 | 发之前检查内容 | [19](ch19-send-text.md)、[21](ch21-send-markdown.md) | 模拟接口；⚠ 真实服务器未实测 |
| 45002 | 消息内容大小超过限制。帮助：文本最长 2048 字节，图文最长 666K 字节 | text、markdown 的 content 超过 2048 **字节**（汉字 3 字节，不到 700 个汉字就超；markdown 标记也算）；mpnews 正文超过 666K 字节 | 用 `Encoding.UTF8.GetByteCount` 检查，不要用 `Length`；超了就拆分，长文改发 mpnews | [19](ch19-send-text.md)、[21](ch21-send-markdown.md)、[28](ch28-send-mpnews.md)、[30](ch30-notice-to-chats.md) | 模拟接口（第 19、21、28 章）；⚠ 真实服务器未实测（第 30 章标 ⚠ 未实测） |
| 40035 | 不合法的参数 | 模拟接口在这些情况下返回它：msgtype 和同名字段对不上（第 21、25、26 章）；textcard 的 title、description、url 有一个为空（第 22 章）；news、mpnews 是 0 条（第 23、28 章）；mpnews 没有 content（第 28 章）。真实服务器在这些情况下返回什么，文档没写 | 字段名和 msgtype 一致；必填字段都要有值；没内容就不发 | [21](ch21-send-markdown.md)、[22](ch22-send-textcard.md)、[23](ch23-send-news.md)、[25](ch25-send-image.md)、[26](ch26-send-file.md)、[28](ch28-send-mpnews.md)、[20](ch20-mention.md) | 模拟接口；⚠ 真实服务器的错误码未实测 |
| 40058 | 请求参数不合法。帮助里列了 JSON 不合法、参数长度或数组个数超限、要求 POST 却用了 GET 等 | `mentioned_list` 写成了字符串时可能报它（也可能是 40035 或被忽略） | 确认是字符串数组；按文档用对 GET、POST | [20](ch20-mention.md)、[5](ch05-post-json.md) | ⚠ 未实测 |
| 40033 | 不合法的请求字符：不能包含 `\uxxxx` 格式的字符 | `PostAsJsonAsync` 没传 json 设置，中文和 `<`、`>`、`&` 被转成了 `\uXXXX`。群聊接口会不会这样检查 ⚠ 未核实 | 每次发送都传第三个参数 json（第 5 章 5.4 节） | [5](ch05-post-json.md) | ⚠ 未实测 |
| 40007 | 不合法的 media_id 参数。帮助：media_id 3 天有效；类型要符合接口要求（发图片不能用音频的 media_id） | media_id 写错、超过 3 天、存起来下周再用；上传的 type 和发送的 msgtype 不一致；mpnews 的 thumb_media_id 不存在 | 上传和发送写在同一个程序里，每次重新上传；type 和 msgtype 写成同一个值 | [25](ch25-send-image.md)、[26](ch26-send-file.md)、[27](ch27-send-voice-video.md)、[28](ch28-send-mpnews.md)、[6](ch06-check-errcode.md) | 模拟接口（type 不一致要开 `MOCK_MEDIA_CHECK=1`，第 27 章）；⚠ 真实服务器未实测 |
| 41006 | 缺少 media_id 参数 | mpnews 没有 thumb_media_id，或者照抄 news 写成了 picurl；图片消息没写 media_id（是否返回这个码 ⚠ 未实测，第 25 章） | 先上传封面，填 thumb_media_id | [28](ch28-send-mpnews.md)、[25](ch25-send-image.md) | 模拟接口（第 28 章）；⚠ 真实服务器未实测 |
| 41016 | 缺少 title 参数：发图文消息时标题必填 | mpnews 文章没有 title 或是空字符串 | 每篇都写标题 | [28](ch28-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测 |
| 45008 | 图文消息的文章数量不符合系统限制：不能超过 8 条 | news 超过 8 条；mpnews 超过 8 篇 | 发前检查条数，多了分批或取最新 8 条 | [23](ch23-send-news.md)、[28](ch28-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测 |
| 45032 | 图文消息 author 参数长度超过限制：最长 64 字节 | mpnews 的作者写得太长 | 作者写短一点 | [28](ch28-send-mpnews.md) | ⚠ 未实测 |

发消息时没有错误码、但效果不对的情况：

| 现象 | 原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|
| 返回 0，被 @ 的人没有提醒 | `mentioned_list` 填了姓名；写成了字符串；放错了层；对方不在群里 | 填账号；用 `appchat/get` 确认对方在群里 | [20](ch20-mention.md) | 模拟接口（都返回 0）；⚠ 手机上的表现未实机验证 |
| 正文原样显示 `<@lisi>` | 对方客户端低于 5.0.6 | 改用 `mentioned_list` | [20](ch20-mention.md) | ⚠ 未实机验证 |
| markdown 显示出 `**`、`##` | 用了子集以外的写法；`#` 后面没空格 | 对照第 21 章 21.1 节的语法表 | [21](ch21-send-markdown.md) | ⚠ 未实机验证 |
| 卡片、图文、视频的标题或按钮文字少一截 | 超过 128 / 512 字节或 4 个字，被截断，不报错 | 发前用 `GetByteCount` 检查 | [22](ch22-send-textcard.md)、[23](ch23-send-news.md)、[27](ch27-send-voice-video.md) | ⚠ 未实机验证 |
| 图文的图片不显示、点开 404 | picurl、url 是内网地址、要登录或拼错 | 发前在手机浏览器打开一次 | [22](ch22-send-textcard.md)、[23](ch23-send-news.md) | ⚠ 未实机验证 |
| 群里的文件名是问号或乱码 | 中文 filename 没按 UTF-8 写 | 按第 26 章 26.3 节写 Content-Disposition | [26](ch26-send-file.md) | 模拟接口收到的头实测；群里显示 ⚠ 未实机验证 |
| 保密消息发了不支持的格式 | 不在 14 种格式里（例如 csv、zip） | 本地先检查扩展名 | [26](ch26-send-file.md) | ⚠ 未实测，结果 ⚠ 未核实 |

## B.5 素材上传

这几个码都出现在 `media/upload`（[第 24 章](ch24-upload-media.md)）。带假 token 上传时真实服务器返回 40014、不带 token 返回 41001（✅ 真实服务器，第 24、26 章），说明 multipart 请求能送到接口；下面的码要有效 token 才能看到。

| errcode | 官方含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| 40005 | 不合法的 type 参数 | type 写成了扩展名（`png`），或者没写 | 只能是 image、voice、video、file | [24](ch24-upload-media.md)、[25](ch25-send-image.md)、[26](ch26-send-file.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40006 | 不合法的文件大小 | 文件不超过 5 个字节，例如空文件、路径错了读到空内容 | 检查文件路径和内容 | [24](ch24-upload-media.md)、[25](ch25-send-image.md)、[26](ch26-send-file.md)、[27](ch27-send-voice-video.md) | 模拟接口（第 24 章）；⚠ 真实服务器未实测 |
| 44001 | 多媒体文件为空：确认 header 和 body 的内容正确 | multipart 里文件部分的名字不是 `media`（写成 `file`、`upload`）；用 `PostAsJsonAsync` 发了 JSON | 用 `MultipartFormDataContent`，部分名写 `media` | [24](ch24-upload-media.md)、[25](ch25-send-image.md)、[26](ch26-send-file.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40004 | 不合法的媒体文件类型 | type=image 传了 PDF、BMP、GIF；语音不是 AMR（MP3 改了扩展名）；视频不是 MP4 | type 和格式对应；语音用 ffmpeg 转 AMR（第 27 章） | [24](ch24-upload-media.md)、[25](ch25-send-image.md)、[27](ch27-send-voice-video.md) | 模拟接口（第 27 章，`MOCK_MEDIA_CHECK=1`）；⚠ 真实服务器未实测（第 24、25 章标 ⚠ 未实测） |
| 45001 | 多媒体文件大小超过限制。全局错误码写：图片、音频不超过 5M，文件不超过 20M | 超过第 24 章 24.2 表里的上限：image 10MB、voice 2MB、video 10MB、file 20MB。图片和语音的上限，上传文档和全局错误码不一致，⚠ 未核实以哪个为准 | 压缩图片（5MB 以内最稳妥）、视频压到 720p；文件太大就拆分或改发链接 | [24](ch24-upload-media.md)、[26](ch26-send-file.md)、[27](ch27-send-voice-video.md) | 模拟接口（第 27 章）；⚠ 真实服务器未实测（第 24、26 章标 ⚠ 未实测） |
| 45007 | 语音播放时间超过限制：不能超过 60 秒 | 语音超过 60 秒 | ffmpeg 转换时加 `-t 58` | [27](ch27-send-voice-video.md) | ⚠ 未实测，取自全局错误码 |

上传相关的非错误码问题：成功时 errmsg 是空字符串，判断 `errmsg == "ok"` 会把成功当失败；`created_at` 在文档示例里是字符串，直接 `(long)` 转换会抛异常（[第 24 章](ch24-upload-media.md)）。

## B.6 频率

| errcode 或现象 | 官方含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| 45009 | 接口调用超过限制。帮助：分钟级的拦截 1 分钟后自动解除；只有系统失败才需要重试；Secret 错误多次会让同一 IP 被禁用一小时；地址带 `debug=1` 时每分钟只有 5 次 | 群多时短时间内调用太多；企业每分钟 2 万人次或每小时的额度用完（所有应用共用）；一小时内改群超过 1000 次；Secret 错了还循环重试；地址里带了 `debug=1` | 等满 60 秒只重发一次；循环里加等待（第 29 章按「群人数 × 3」毫秒算）；同一个群的多次修改合并成一次调用；先把 Secret 弄对；去掉 `debug=1` | [29](ch29-send-limits.md)、[4](ch04-access-token.md)、[12](ch12-list-all-chats.md)、[13](ch13-add-members.md)、[30](ch30-notice-to-chats.md)、[2](ch02-app-and-visibility.md) | 模拟接口（第 12、29、30 章，`MOCK_RATE_LIMIT`）；⚠ 真实服务器未实测，真实 errmsg 原文 ⚠ 未核实 |
| 45033 | 接口并发调用超过限制 | 多线程、`Task.WhenAll` 同时发了很多请求 | 一条一条按顺序发 | [29](ch29-send-limits.md) | ⚠ 未实测 |
| 返回 0，成员说少收了消息 | 不是错误码。一个成员一分钟内收到同一应用超过 200 条（几个群加起来），超出的被丢弃，接口不报错 | 每条之间至少隔 0.3 秒；同一个群的多条通知合并成一条 | [29](ch29-send-limits.md)、[19](ch19-send-text.md) | ⚠ 未实机验证（取自 90248） |
| 返回 0，成员当天后来的消息都没收到 | 一个成员当天收到同一应用超过 1 万条 | 查程序是不是在重复发送 | [29](ch29-send-limits.md) | ⚠ 未实机验证（取自 90248） |

## B.7 本书程序和模拟接口自己的码

这两个码不是企业微信真实服务器在这些情况下返回的，看到时要先分清来源。

| 码 | 是谁定的 | 含义 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| -1（发送记录表 `dbo.NoticeSendLog.ErrCode`） | 第 30 章的程序 | **没有调用接口**：找不到可用的群（没有这个用途，或这个用途的群都停用了），或者网络出错（`HttpRequestException`） | 没有群：建群并登记用途（第 9 章），再把通知改回 pending；网络错误：查网络、代理、防火墙，下次运行自动重发 | [30](ch30-notice-to-chats.md)、[31](ch31-scheduled-task.md) | 模拟接口（没有群；把地址改错模拟网络错误） |
| -1（企业微信返回的 errcode） | 官方全局错误码 | 系统繁忙：服务器暂时不可用，建议稍后重试，不超过 3 次 | 重试要有上限 | [6](ch06-check-errcode.md) | ⚠ 未实测 |
| 404（errcode） | 本书的模拟接口 | 模拟接口不认识这个地址或方法（例如 `appchat/creat`、用 GET 调 `appchat/send`），返回 HTTP 200 + errcode 404。真实服务器在这种情况下是 HTTP 404 空正文（不带有效 token 时）或 40014（带假 token 时），见 B.8 | 对照官方文档检查接口名和方法 | [6](ch06-check-errcode.md) | 模拟接口 |

两个 -1 撞在了一起：第 30 章约定「-1 是本程序自己定的，企业微信的错误码里没有负数」，而官方全局错误码里有 -1「系统繁忙」，第 6 章也列了它。在 `dbo.NoticeSendLog` 里看到 -1 时，看 `ErrMsg` 列：第 30 章的程序写的是「没有可用的群（用途：…）」或「网络错误：…」。

## B.8 网络和 HTTP

这一类没有 errcode：请求没到接口，或者 .NET 在读返回之前就出错了。排查方法见 [附录 C](appendix-c-debugging.md) C.1。

| 现象 | 含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| HTTP 301 Moved Permanently，正文是 HTML | 服务器要求改用 https | 地址写成了 `http://`。`HttpClient` 会自动跟过去，程序表面正常，但 token 已经明文走过一遍网络 | 地址一律写 `https://` | [1](ch01-what-is-appchat.md)、[3](ch03-trusted-ip.md) | ✅ 真实服务器 |
| HTTP 404，正文为空 | 接口不存在 | 接口名拼错，并且地址里没有有效的 token（`access_token=` 是空的）。带假 token 时真实服务器先报 40014，看不出拼错 | 打印 `resp.StatusCode`，对照文档逐字检查地址 | [6](ch06-check-errcode.md)、[1](ch01-what-is-appchat.md) | ✅ 真实服务器（第 6 章 `appchat/creat`） |
| `JsonException: The input does not contain any JSON tokens` | 正文是空的，解析不了 | POST 的地址拼错，服务器回 404 空正文，`ReadFromJsonAsync` 读空正文时抛出 | 同上；先 `ReadAsStringAsync` 看原文（附录 C.2） | [6](ch06-check-errcode.md) | ✅ 真实服务器 |
| `HttpRequestException: … 404 (Not Found)` | 状态码不是 2xx | GET 的地址拼错，`GetFromJsonAsync` 遇到非 2xx 直接抛出 | 对照文档检查地址 | [6](ch06-check-errcode.md)、[4](ch04-access-token.md) | ⚠ 未单独实测 |
| `HttpRequestException: Connection refused`（内层 `SocketException`） | 连不上服务器 | 网络断了、代理或防火墙拦了 `qyapi.weixin.qq.com`；地址写错（第 30 章把地址改成 `127.0.0.1:1` 模拟） | 查网络；第 30 章的程序记成 -1，下次重发；网络出错时 `break`，不要每条都试 | [30](ch30-notice-to-chats.md)、[31](ch31-scheduled-task.md) | 模拟接口（改错地址） |
| 提示无法连接、找不到主机 | 电脑上不了外网 | 公司防火墙；没联网 | 浏览器打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken`，能看到一段 JSON 就说明网络通 | [1](ch01-what-is-appchat.md) | ⚠ 未实测 |
| 同一条通知在群里出现两次 | 消息发出去了，返回时网络断了，程序记成失败后重发 | 少见 | 第 30 章 30.6 节说明 | [30](ch30-notice-to-chats.md) | ⚠ 未实测 |
| PowerShell 里 curl 输出一张属性表，不是 JSON | `curl` 是 PowerShell 的别名 | 写的是 `curl`，不是 `curl.exe` | 写成 `curl.exe` | [1](ch01-what-is-appchat.md) | ⚠ 未实机验证 |
| curl 报 `Failed to open/read local data from file` | 找不到请求体文件 | 当前目录下没有 `body.json` | 先 `cd D:\wecom-chat`，或写完整路径 `-d "@D:\wecom-chat\body.json"` | [1](ch01-what-is-appchat.md) | ⚠ 未实机验证 |
| token 是空的，没报错；或 `NullReferenceException`（堆栈里有 `JsonNode.op_Explicit`） | 按字段名取到了 null | 字段名写错（`accessToken`、少了 `chat_info` 这一层）；没检查 errcode 就取值 | 字段名照抄文档；先检查 errcode | [4](ch04-access-token.md)、[6](ch06-check-errcode.md)、[11](ch11-get-chat.md) | ✅ 模拟接口 |

## B.9 数据库

SQL Server 的错误号全世界统一，中文版 Windows 上消息文字是中文，错误号不变（[第 9 章](ch09-save-chatid.md)）。`SqlException` 后面括号里的 `0x80131904` 是 .NET 的异常 HResult，所有 `SqlException` 都一样，要看的是错误号。

| 错误 | 含义 | 常见原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|---|
| SqlException 18456 | 登录失败 | SQL 登录的用户名或密码错；Windows 账号在 SQL Server 里没有登录名；放进任务计划程序后换了运行账号（报「用户 'NT AUTHORITY\…' 登录失败」） | 核对连接串；给运行程序的账号建登录名并映射到 WeComDemo；或改用 SQL 登录 | [9](ch09-save-chatid.md)、[12](ch12-list-all-chats.md)、[31](ch31-scheduled-task.md) | ✅ 沙箱 SQL Server（SQL 登录）；任务计划程序里的情况 ⚠ 未实机验证 |
| SqlException 4060 | 无法打开数据库 | `Database=` 写错，或库没建 | 核对库名；按第 9 章 9.2 节建库 | [9](ch09-save-chatid.md)、[12](ch12-list-all-chats.md) | ✅ 沙箱 SQL Server |
| SqlException 2627 | 违反主键约束 | 同一个 chatid 写了两次 | 不用重复写；先查已有的行对不对 | [9](ch09-save-chatid.md) | ✅ 沙箱 SQL Server |
| SqlException 208 `Invalid object name 'dbo.WeComAppChat'` | 表不存在 | 建表脚本执行到了 master 库 | 脚本前加 `USE WeComDemo;`，在 WeComDemo 里重新执行 | [9](ch09-save-chatid.md) | ⚠ 未实测 |
| pre-login handshake / `Certificate failed chain validation` | 证书验证不过 | 新驱动默认加密并验证证书，连接串里没有 `TrustServerCertificate=True` | 内网加上它；或给服务器配正式证书 | [9](ch09-save-chatid.md) | ✅ 沙箱 SQL Server |
| 等十几秒后报 error 40 / error 26 | 找不到服务器 | `Server=` 写错；Express 版没写 `\SQLEXPRESS`；服务没启动 | 用 SSMS 能连上的服务器名，原样抄进连接串 | [9](ch09-save-chatid.md) | ⚠ 未实测 |
| `InvalidOperationException: There is already an open DataReader…` | 同一个连接上 reader 还开着 | 在 `while (reader.Read())` 里执行了别的命令 | 先读进 List 或 `DataTable`，再循环 | [12](ch12-list-all-chats.md)、[30](ch30-notice-to-chats.md) | ✅ 沙箱 SQL Server |
| `InvalidCastException`（读可为空的列） | 列值是 NULL（`DBNull`） | 直接 `(string)` 转换 `Purpose` 这类可为空的列 | 先判断 `is DBNull`，或 SQL 里写 `ISNULL(Purpose, N'')` | [12](ch12-list-all-chats.md) | ⚠ 未实测 |
| 发送记录的 ChatId 写成了 `"null"` 或报错 | ADO.NET 参数不认 C# 的 `null` | 参数值直接传了 `null` | `(object?)chatId ?? DBNull.Value` | [30](ch30-notice-to-chats.md) | 第 30 章踩坑警告，未标实测 |
| 群名里有单引号，INSERT 报语法错误 | SQL 被拼坏了 | 用字符串拼 SQL | 一律参数化查询 | [9](ch09-save-chatid.md) | 第 9 章踩坑警告，未标实测 |
| 编译警告 NU1902、NU1903 | 间接依赖有已知漏洞 | `Microsoft.Data.SqlClient` 7.1.1 间接引用了 Pkcs 9.0.18 | 再装 `System.Security.Cryptography.Pkcs` 10.0.16 | [9](ch09-save-chatid.md) | ✅ 沙箱实测 |

## B.10 编译和运行

| 错误 | 原因 | 处理办法 | 章节 | 实测状态 |
|---|---|---|---|---|
| CS1061 `'HttpClient' does not contain a definition for 'GetFromJsonAsync'`（或 `PostAsJsonAsync`） | 少了 `using System.Net.Http.Json;` | 加上这一行 | [4](ch04-access-token.md)、[5](ch05-post-json.md) | ✅ 编译实测；中文版 VS 的文字 ⚠ 未实机验证 |
| `The name 'JavaScriptEncoder' does not exist in the current context` | 少了 `using System.Text.Encodings.Web;` | 加上 | [5](ch05-post-json.md) | ✅ 编译实测 |
| warning CS8602 | 编译器提醒这里可能是 null | 多半是少了一次 errcode 检查 | [6](ch06-check-errcode.md) | ✅ 编译实测 |
| CS0826 | 数组里几个匿名对象的字段不一样 | 字段写成一样，或改用 `JsonArray` + `JsonObject` | [23](ch23-send-news.md) | ✅ 沙箱编译实测 |
| CS0126 | 顶级语句里有了 `return 1;`，其他 `return;` 也必须带值 | 所有 `return` 都写数字 | [31](ch31-scheduled-task.md) | ✅ 实测（英文原文）；中文译文 ⚠ 未实机验证 |
| `FileNotFoundException`（VS 里按 F5） | 调试时当前目录是 `bin\Debug\net10.0` | 文件设成「如果较新则复制」，或写完整路径 | [24](ch24-upload-media.md) | ⚠ 未实机验证 |
| 任务「上次运行结果」0x1 | 第 31 章约定：有通知发送失败 | 看日志里的 errmsg，或查 `dbo.NoticeSendLog` | [31](ch31-scheduled-task.md) | 模拟接口 |
| 任务「上次运行结果」0x2 | 第 31 章约定：取不到 access_token（日志里 40013、40001、60020 等） | 按 B.2 处理 | [31](ch31-scheduled-task.md) | ✅ 真实服务器（40013，退出码 2） |
| 0xE0434352，日志里只有「开始运行」 | 程序中途出了未处理的异常 | 把整个程序包进 `try/catch` 写日志（第 31 章练习 2） | [31](ch31-scheduled-task.md) | ⚠ 未实机验证 |
| 不是 0x0，也没有日志文件 | 没填「起始于」，找不到 appsettings.json | 填「起始于」，或用 `AppContext.BaseDirectory` | [31](ch31-scheduled-task.md) | ✅ 沙箱实测（换当前目录运行）；任务计划程序 ⚠ 未实机验证 |
| ffmpeg 报 `Only 8000Hz sample rate supported` | AMR-NB 只支持 8000Hz | 加 `-ar 8000 -ac 1` | [27](ch27-send-voice-video.md) | ✅ 沙箱实测 ffmpeg |

## B.11 本附录收录了多少

| 小节 | 企业微信 errcode | 其他错误 |
|---|---|---|
| B.2 凭证和权限 | 10 | |
| B.3 群聊会话 | 22 | 5 种「返回 0」现象 |
| B.4 消息内容 | 11 | 7 种显示问题 |
| B.5 素材上传 | 6 | |
| B.6 频率 | 2 | 2 种丢消息 |
| B.7 自己的码 | -1（官方「系统繁忙」） | 第 30 章的 -1、模拟接口的 404 |
| B.8～B.10 | | 网络和 HTTP 10 种，数据库 11 种，编译和运行 11 种 |

企业微信的 errcode 一共 52 个（含 -1）。其中 ✅ 真实服务器实测过的是 40013、40014、41001、41002、41004 五个，其余要真实企业才能触发。

---

[返回目录](../README.md)
