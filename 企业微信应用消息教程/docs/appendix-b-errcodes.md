# 附录 B 错误码速查

> 返回 [目录](../README.md)

这个附录把第 1–32 章「出错了怎么办」「改坏一处试试」「⚠ 踩坑警告」里出现过的错误汇总到一处。拿到一个 errcode、一个异常或一个看不懂的现象时，用它查官方含义、本书里什么情况会遇到、怎样处理、哪几章讲过、实测到什么程度。

## B.1 怎样用这张表

先按你看到的东西找到小节：

| 你看到的 | 去哪一节 |
|---|---|
| 取 token 就失败：40013、40001、41002、41004；或者 40014、41001、42001、60020、48002、301002、40056、41011 | B.2 凭证、应用和 IP |
| 81013、82001、40031、40032、82002、82003、40068、60011 | B.3 接收人 |
| 40008、40035、44004、45002、40033、40074、41010、41016、45008、41006、40007 | B.4 消息内容 |
| 上传文件时报 40004、40005、40006、44001、45001、45007 | B.5 素材 |
| 撤回时报 42052、40035 | B.6 撤回 |
| 45009；或者返回 0 但消息没收到 | B.7 频率，B.11 返回 0 却有人没收到 |
| -1、-99、模拟接口的 404 | B.8 本书自己的码和「系统繁忙」 |
| 没有 errcode：HTTP 301、404，`JsonException`、`HttpRequestException`、`TaskCanceledException` | B.9 网络和 HTTP |
| `SqlException`、编译错误 CSxxxx、任务计划程序的 0x1 | B.10 数据库、编译和运行 |

![拿到一个错误，先看它出现在哪一步](images/appendix-b-01-错误出现在哪一步.png)

同一个错误码出现在哪一步，往往就说明了是哪一类问题。图里每一步的码都能在本附录对应的小节查到。

几条约定：

- 「官方含义」按官方 [全局错误码 90313](https://developer.work.weixin.qq.com/document/path/90313) 转述（2026-12 抓取核对，内容已转述）。各章说法和官方有出入时，在「本书里什么情况会遇到」一列写明，以官方为准。
- 「实测」照各章原样汇总，没有升级：
  - **✅ 真实服务器**：至少有一章用假企业 ID、假 access_token 或缺参数，在真实服务器上实测过；
  - **模拟接口**：在本书模拟接口上演示过。模拟接口按全局错误码返回，真实服务器在这种情况下返回哪个码 ⚠ 未实测；
  - **⚠ 未实测**：没有一章实测过，含义取自全局错误码文档；
  - 数据库、编译类写「沙箱实测」或「⚠ 未实测」，和各章一致。几章对同一个码标法不一样时，两种都列出。
- 模拟接口的 errmsg 是按含义写的英文，后面跟 `hint: [mock], from ip: 127.0.0.1`；真实服务器的 errmsg 原文以你看到的为准。程序只按 errcode 的数字判断（[第 7 章](ch07-check-result.md)）。
- 「章节」列第一个是讲得最详细的那一章。
- 业务类错误码（81013、40035 这些）要真实企业带有效 token 才会出现。带假 token 时真实服务器先查凭证，直接返回 40014，看不到后面的码（[第 1 章](ch01-what-is-app-message.md)、[第 9 章](ch09-send-to-many.md)）。所以 B.3 以后几乎没有 ✅。

## B.2 凭证、应用和 IP

| errcode | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 40013 | 不合法的 CorpID | 企业 ID 填错、少复制、多了空格、`ww` 写成 `wx`。本书示例企业 ID 是假的，连真实服务器时每个程序都停在取 token 这一步 | 到管理后台「我的企业」→「企业信息」最下方重新复制。先查企业 ID，对了才轮到 Secret | [2](ch02-create-app.md)、[5](ch05-access-token.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)、[12](ch12-send-to-all.md)、[15](ch15-send-text.md)、[19](ch19-upload-media.md)、[20](ch20-send-image.md)、[30](ch30-notice-to-users.md)、[32](ch32-scheduled-task.md) 等 | ✅ 真实服务器 |
| 40001 | 不合法的 secret 参数。帮助列了三种原因：没传进 secret 和 corpid；corpid 和 secret 不匹配（例如重置了 Secret 还在用旧的）；应用已停用 | Secret 复制错、复制成别的应用的、被重置过；应用停用。模拟接口把 Secret 写成 `wrong` 当作这种情况 | 回应用详情页重新查看、完整复制；确认应用是启用状态 | [2](ch02-create-app.md)、[5](ch05-access-token.md)、[30](ch30-notice-to-users.md)、[32](ch32-scheduled-task.md) | 模拟接口（第 5 章）；⚠ 真实服务器未实测 |
| 41002 | 缺少 corpid 参数 | 地址里 `corpid=` 是空的或没写 | 检查 `corpid=` 的拼写和值 | [2](ch02-create-app.md)、[5](ch05-access-token.md) | ✅ 真实服务器 |
| 41004 | 缺少 secret 参数 | 参数名写成 `secret`（应该是 `corpsecret`），或值是空的。第 4 章故意不带参数调 `gettoken`，从返回里读 from ip；第 32 章环境变量没设、Secret 是空字符串 | 检查 `corpsecret=`；第 32 章程序先检查环境变量 | [2](ch02-create-app.md)、[4](ch04-trusted-ip.md)、[5](ch05-access-token.md)、[32](ch32-scheduled-task.md) | ✅ 真实服务器（第 32 章的情况是模拟接口，真实服务器 ⚠ 未实测） |
| 40014 | 不合法的 access_token。帮助：token 过期、有非法字符解析不出、token 类型用错 | token 写错、复制少了；拿 Secret 当 token。带假 token 时，接口名拼错（`message/sendd`）、人数超限、请求体有错也都先报它，看不出别的问题 | 先确认取 token 那一步 errcode 是 0；重新调 `gettoken`。第 31 章遇到它先换 token 再重发 | [1](ch01-what-is-app-message.md)、[4](ch04-trusted-ip.md)、[6](ch06-post-json.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)、[31](ch31-retry-and-recall.md)，第 8–32 章每章都测过 | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数。帮助：不能为空，要拼在地址里，不能放在请求体里 | `?access_token=` 漏了；token 放进了请求体（第 6 章）；**取 token 失败了没发现，token 是 null，拼出来是 `access_token=`**（第 7 章：真正的原因在上一步） | 取 token 后先判断 errcode；检查地址 | [1](ch01-what-is-app-message.md)、[5](ch05-access-token.md)、[6](ch06-post-json.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)，第 10–29 章 | ✅ 真实服务器 |
| 42001 | access_token 已过期，需要重新获取 | 程序运行时间超过 token 有效期还在用开头取的 token；模拟接口用 `MOCK_TOKEN_TTL=3` 演示 | 重新调 `gettoken`。第 31 章遇到它先换 token 再发 | [5](ch05-access-token.md)、[31](ch31-retry-and-recall.md)、[30](ch30-notice-to-users.md) | 模拟接口（第 31 章，`MOCK_TOKEN_TTL=3`）；⚠ 真实服务器未实测 |
| 60020 | 不安全的访问 IP。帮助：自建应用要把本企业服务器 IP 配到应用的「企业可信IP」，配完 1 分钟后生效 | 公网 IP 没加；加的是内网 IP；加到了别的应用；刚加还没生效；开发电脑能用，部署到服务器后出现（服务器出口 IP 不同） | 把 errmsg 里 from ip 后面的 IP 加进「通知助手」的可信 IP，等 1 分钟 | [4](ch04-trusted-ip.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)、[19](ch19-upload-media.md)、[30](ch30-notice-to-users.md)、[32](ch32-scheduled-task.md) | 模拟接口（`MOCK_BLOCK_IP=1`，第 4、7 章）；⚠ 真实服务器未实测 |
| 48002 | API 接口无权限调用。帮助第 2 条：通讯录同步助手的 token 不能用来发消息；第 8 条：非小程序的应用不能调用小程序通知消息 | 用通讯录同步的 Secret 换 token 去发消息 | 换成「通知助手」的 Secret | [2](ch02-create-app.md)、[31](ch31-retry-and-recall.md) | ⚠ 未实测 |
| 301002 | 无权限操作指定的应用。帮助：access_token 要有指定应用的权限，例如请求体里写了 agentid 14，token 却是另一个应用生成的 | agentid 写成了别的应用的（示例企业的 1000003） | agentid 和 Secret 用同一个应用的 | [2](ch02-create-app.md)、[8](ch08-send-to-one.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40056 | 不合法的 agentid。帮助：agentid 要是整数，管理端要存在这个应用 | agentid 写成企业里不存在的数字（1000009、1000099） | 回应用详情页核对 AgentId；写成整数 | [2](ch02-create-app.md)、[8](ch08-send-to-one.md)、[6](ch06-post-json.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 41011 | 缺少 agentid 参数 | 请求体里没写 agentid；写成 `agentId`、`AgentId` 时模拟接口当成没写 | 补上，字段名全小写 | [2](ch02-create-app.md)、[8](ch08-send-to-one.md) | 模拟接口；⚠ 真实服务器未实测 |

## B.3 接收人

| errcode 或现象 | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 81013 | UserID、部门 ID、标签 ID 全部非法或无权限。帮助：一是被删除了，改接收人；二是被移出了可见范围，在管理端加回去 | 唯一的接收人孙七不在可见范围；账号拼错（`nobody`）；用逗号分隔；toparty 写成部门名或可见范围的上级部门；totag 写成标签名；`@ALL`、`all` 写错；分批后某一批全是无效账号 | 打印请求里的名单逐个查；**不要重试**；查可见范围（第 3 章） | [13](ch13-invalid-receivers.md)、[3](ch03-visibility.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)、[9](ch09-send-to-many.md)、[10](ch10-send-to-party.md)、[11](ch11-send-to-tag.md)、[12](ch12-send-to-all.md)、[14](ch14-receivers-from-db.md)、[30](ch30-notice-to-users.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 82001 | 指定的成员/部门/标签全部为空 | 三个字段都没写或都是空字符串；属性名写成 `ToUser` 被序列化成 `toUser`（第 6 章）；从数据库查到 0 人仍然发送（第 14 章）；通知表 ToUser、ToParty 都是 NULL（第 30 章） | 发送前检查名单是否为空。82001 是**没写人**，81013 是**写了人但都无效**。模拟接口 82001 的 errmsg 是 `All touser & toparty & totag invalid`，看起来像 81013，那是模拟接口写的文字（⚠ 真实服务器的 errmsg 未实测） | [13](ch13-invalid-receivers.md)、[6](ch06-post-json.md)、[9](ch09-send-to-many.md)、[14](ch14-receivers-from-db.md)、[30](ch30-notice-to-users.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测（官方只说三者不能同时为空，没写返回哪个码；第 14 章写明也可能是 81013 或 40035） |
| 40032 | 不合法的 UserID 列表长度。帮助：发消息接口最多指定 1000 人 | touser 超过 1000 个账号；`Chunk(1500)` 分批写错 | `Chunk(1000)` 分批，每批单独检查结果 | [9](ch09-send-to-many.md)、[14](ch14-receivers-from-db.md) | 模拟接口；⚠ 真实服务器未实测（带假 token 发 1001 人，真实服务器先报 40014，✅） |
| 40031 | 不合法的 UserID 列表：检查拼写、是否都在应用可见范围内 | 什么情况下返回它而不是 invaliduser 或 81013，官方没写 | 按 invaliduser 的办法查 | [9](ch09-send-to-many.md)、[13](ch13-invalid-receivers.md) | ⚠ 未实测 |
| 82002 | 不合法的 PartyID 列表长度：发消息单次不能超过 100 个部门 | toparty 写了 100 个以上部门 | 分批；或改发上级部门（先确认下级部门是否包含，见 B.11） | [10](ch10-send-to-party.md) | ⚠ 未实测 |
| 82003 | 不合法的 TagID 列表长度：发消息单次不能超过 100 个标签 | totag 写了 100 个以上标签 | 分批 | [11](ch11-send-to-tag.md) | ⚠ 未实测 |
| 40068 | 不合法的标签 ID：未指定或不存在 | 发消息时返回它还是把标签列进 invalidtag，官方没写 | 核对标签 ID | [11](ch11-send-to-tag.md) | ⚠ 未实测 |
| 60011 | 指定的成员/部门/标签参数无权限。帮助第 1 条：不在应用的可见范围之内 | 发消息时会不会返回它，官方没写 | 查可见范围 | [10](ch10-send-to-party.md) | ⚠ 未实测 |
| 40071、40072 | 标签名已经存在；标签名长度不合法（不能为空，最长 32 个字） | 这是建标签接口的码。本书在后台手工建标签，不会看到 | 无 | [11](ch11-send-to-tag.md) | 只提到，不涉及 |

返回 0 但 invalid 字段有值的情况，见 B.11。

## B.4 消息内容

| errcode | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 40008 | 不合法的 msgtype 参数 | 写成 `txt`、`md`、`Markdown`、`text_card`、`templatecard`。它只是字符串，编译器不检查 | 对照附录 A 的 A.4 全小写照抄 | [8](ch08-send-to-one.md)、[15](ch15-send-text.md)、[16](ch16-send-markdown.md)、[17](ch17-send-textcard.md)、[24](ch24-card-text-notice.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数。帮助里写的几条是 userlist、partylist 这类数组参数的格式问题 | **模拟接口自己定的**用法：msgtype 和同名对象对不上（第 8、20 章）；textcard 缺 title、description、url（第 17 章）；news 没有 url 和小程序、articles 是空数组（第 18 章）；非 mpnews 用了 safe=2（第 21 章）；mpnews 没有 content（第 23 章）；模板卡片漏 card_action、card_type 拼错、没有图片、action_menu 没有 task_id（第 24、25 章）；撤回的 msgid 不存在或已撤回（B.6） | 照各章「接口原始格式」核对必填字段；字段名和 msgtype 一致 | [8](ch08-send-to-one.md)、[17](ch17-send-textcard.md)、[18](ch18-send-news.md)、[20](ch20-send-image.md)、[21](ch21-send-file.md)、[23](ch23-send-mpnews.md)、[24](ch24-card-text-notice.md)、[25](ch25-card-news-notice.md)、[31](ch31-retry-and-recall.md) | 模拟接口（⚠ 错误码是模拟接口定的，真实服务器未实测） |
| 44004 | 文本消息 content 参数为空 | text 或 markdown 的 content 是空字符串 | 发之前 `string.IsNullOrWhiteSpace` 检查 | [15](ch15-send-text.md)、[16](ch16-send-markdown.md)、[8](ch08-send-to-one.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 45002 | 消息内容大小超过限制。帮助：文本最长 2048 字节，图文最长 666K 字节 | markdown 超过 2048 字节（文档没写超了怎样，模拟接口按报错）；mpnews 的 content 超过 666K 字节。**text 超过 2048 字节不报错，是截断**（见 B.11） | 用 `Encoding.UTF8.GetByteCount` 检查，不要用 `Length`；长文改发 mpnews 或拆分 | [16](ch16-send-markdown.md)、[23](ch23-send-mpnews.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40033 | 不合法的请求字符：不能包含 `\uxxxx` 格式的字符 | `PostAsJsonAsync` 没传 json 设置，中文被转成 `\uXXXX`；全角空格即使用了 json 设置也会被转义（第 6、23 章实测）。真实服务器会不会因此拒绝，用假 token 测不出来 | 每次发送都传第三个参数 json；全角空格先换成半角 | [6](ch06-post-json.md)、[15](ch15-send-text.md)、[23](ch23-send-mpnews.md) | ⚠ 未实测 |
| 40074 | news 消息不支持保密消息类型，图文要保密改用 mpnews | news 加了 `safe = 1` | 去掉 safe，或改用 mpnews | [18](ch18-send-news.md)、[21](ch21-send-file.md) | 模拟接口；⚠ 真实服务器未实测 |
| 41010 | 缺少 url 参数 | textcard 没写 url 时可能是它（模拟接口返回 40035） | 加上 url | [17](ch17-send-textcard.md) | ⚠ 未实测 |
| 41016 | 缺少 title 参数：发图文消息时标题必填 | news、mpnews 有一条没有 title 或是空字符串 | 每条都写 title | [18](ch18-send-news.md)、[23](ch23-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测 |
| 45008 | 图文消息的文章数量不能超过 8 条 | news 超过 8 条、mpnews 超过 8 篇。整条被拒，前 8 条也没发出去 | 按 8 条分批 | [18](ch18-send-news.md)、[23](ch23-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测 |
| 41006 | 缺少 media_id 参数 | `image` 里没写 media_id；mpnews 没写 thumb_media_id 或照抄 news 写成了 picurl | 先上传，填 media_id | [20](ch20-send-image.md)、[23](ch23-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测（第 23 章写明也可能是 40007） |
| 40007 | 不合法的 media_id 参数。帮助：media_id 3 天有效；类型要符合接口要求（发图片不能用音频的 media_id） | media_id 写错、超过 3 天；照抄官方示例的 media_id；上传的 type 和 msgtype 不一致（用视频的 media_id 发语音）；mpnews 封面的 media_id 不存在 | 上传和发送写在同一个程序里，每次重新上传；type 和 msgtype 写同一个值 | [20](ch20-send-image.md)、[21](ch21-send-file.md)、[22](ch22-send-voice-video.md)、[23](ch23-send-mpnews.md) | 模拟接口；⚠ 真实服务器未实测 |

## B.5 素材（`media/upload`）

带假 token 上传时真实服务器返回 40014，`type=png` 也一样先报 40014（✅ 真实服务器，[第 19 章](ch19-upload-media.md)），说明凭证先被检查。下面的码要有效 token 才能看到。

| errcode | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 40005 | 不合法的 type 参数 | type 写成扩展名（`png`），或者没写 | 只能是 image、voice、video、file | [19](ch19-upload-media.md)、[20](ch20-send-image.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40006 | 不合法的文件大小 | 文件不超过 5 个字节：空文件、路径错了读到空内容。正好 5 个字节也不行 | 检查文件路径和内容 | [19](ch19-upload-media.md)、[20](ch20-send-image.md) | 模拟接口；⚠ 真实服务器未实测 |
| 44001 | 多媒体文件为空：确认 header 和 body 的内容正确 | multipart 里文件部分的名字不是 `media`；用 `PostAsJsonAsync` 发了 JSON | 用 `MultipartFormDataContent`，部分名写 `media`，头照文档写（第 19 章 19.4 节） | [19](ch19-upload-media.md)、[20](ch20-send-image.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40004 | 不合法的媒体文件类型 | type=image 传了 PDF、BMP、GIF；语音传了 MP3、M4A；视频传了 AVI、MOV | type 和格式对应；语音用 ffmpeg 转 AMR | [22](ch22-send-voice-video.md)、[19](ch19-upload-media.md)、[20](ch20-send-image.md) | 模拟接口（第 22 章，`MOCK_MEDIA_FORMAT=1`）；⚠ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制。全局错误码写：图片不超过 5M，音频不超过 5M，文件不超过 20M | 超过上传文档的上限：image 10MB、voice 2MB、video 10MB、file 20MB。**图片和音频的上限，全局错误码和上传文档不一致**：本书以上传临时素材文档 90253 为准（它是专门的接口文档），全局错误码帮助里的 5M 为什么不同 ⚠ 未核实 | 图片压到 5MB 以内最稳妥；视频压缩；文件太大改发链接 | [19](ch19-upload-media.md)、[21](ch21-send-file.md)、[22](ch22-send-voice-video.md) | 模拟接口（只有第 22 章演示过语音超过 2MB；第 19 章没演示，第 21 章没演示超过 20MB 的文件）；⚠ 真实服务器未实测 |
| 45007 | 语音播放时间超过限制：不能超过 60 秒 | 语音超过 60 秒 | 拆成几段 | [22](ch22-send-voice-video.md) | ⚠ 未实测（模拟接口不检查时长） |

上传相关、没有错误码的坑：成功时 errmsg 是空字符串，判断 `errmsg == "ok"` 会把成功当失败；`created_at` 在文档示例里是字符串，直接 `(long)` 转换会抛异常；中文文件名不设 `HeaderEncodingSelector` 会显示成问号（[第 19 章](ch19-upload-media.md)、[第 21 章](ch21-send-file.md)）。

## B.6 撤回（`message/recall`）

| errcode 或现象 | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 42052 | msgid 已过期：仅可撤回 24 小时内的消息 | 发出超过 24 小时；模拟接口用 `MOCK_RECALL_EXPIRED=1` 演示 | 补发一条更正通知；撤回前先看 SendTime，留 10 分钟余量（第 28 章练习 1） | [28](ch28-recall.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | **模拟接口的规则**：msgid 写错、不存在；同一条撤回两次。官方没写这两种情况返回什么 | msgid 从 `dbo.MessageLog`、`dbo.NoticeSendLog` 取，不手工复制；撤回前先查 Recalled、Status | [28](ch28-recall.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 40058 | 请求参数不合法。帮助第 4 条：撤回消息时报错，请检查发消息和撤回消息是否同一个应用 | 正文没有出现。第 28 章写了「用别的应用的 token 撤回会怎样未实测」，全局错误码的这条帮助是线索 | 撤回用发消息那个应用的 Secret 换的 token | [28](ch28-recall.md)（相关） | ⚠ 未实测 |
| 撤回成功，有人还能看到 | 不是错误码。官方说明只能撤回企业微信端的消息，微信插件端不支持 | 他在微信插件里收的消息 | 补发一条「上一条作废」的说明 | [28](ch28-recall.md)、[31](ch31-retry-and-recall.md) | ⚠ 未实机验证 |
| 表里找不到那条消息的 msgid | 不是错误码 | 发送时没存，或写库失败；msgid 只在发送那次返回里出现 | 发送成功立即写库 | [28](ch28-recall.md) | 沙箱实测写库流程 |

## B.7 频率

| errcode 或现象 | 官方含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| 45009 | 接口调用超过限制。帮助：分钟级的拦截 1 分钟后自动解除；只有系统失败需要重试；Secret 错误多次会让同一 IP 被禁用一小时；地址带 `debug=1` 时每分钟只有 5 次；部分拦截可以用频率自助解封工具 | 基础频率超限（每个企业单个接口每分钟 1 万次）；在循环里反复取 token；Secret 错了还在不断重试。官方写明**发消息不计入基础频率**；每天的人次用完时返回什么文档没写（可能也是 45009，⚠ 未核实） | 等 60 秒后重发；查哪个程序在大量调用；先把 Secret 弄对；去掉 `debug=1` | [29](ch29-send-limits.md)、[2](ch02-create-app.md)、[5](ch05-access-token.md)、[31](ch31-retry-and-recall.md) | 模拟接口（第 29 章，`MOCK_RATE_LIMIT`）；⚠ 真实服务器未实测；gettoken 返回 45009 ⚠ 未实测 |
| 每天的人次用完 | 不是单独的码。每个应用每天不超过「账号上限数 × 200」人次；按天拦截的屏蔽一天 | 程序 bug 在循环里重复发送 | 第二天恢复；查程序 | [29](ch29-send-limits.md) | ⚠ 返回的错误码未核实 |

同一成员每分钟超过 30 条被丢弃的情况没有错误码，见 B.11。

## B.8 本书自己的码和「系统繁忙」

这几个码要先分清是谁定的。

| 码 | 是谁定的 | 含义 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| -1 | 企业微信官方全局错误码 | 系统繁忙：服务器暂时不可用，建议稍后重试，重试不超过 3 次 | 第 31 章把它列为「可以重发」，最多重发 3 次 | [7](ch07-check-result.md)、[31](ch31-retry-and-recall.md) | ⚠ 未实测（真实服务器什么时候返回 -1 无法复现，第 31 章用测试数据模拟） |
| -99 | 网络错误或超时，没拿到返回。**本书自定（第 30 章起），不是企业微信的错误码** | 没拿到返回：网络错误（`HttpRequestException`）；第 31 章起还包括超时（`TaskCanceledException`，第 30 章的程序没有接住超时）。写在 `dbo.NoticeSendLog.ErrCode` 里 | 网络恢复后第 31 章的程序自动重发。**重发前必须开重复消息检查**：超时时消息可能已经发出去了 | [30](ch30-notice-to-users.md)、[31](ch31-retry-and-recall.md)、[32](ch32-scheduled-task.md) | 模拟接口（`MOCK_NET_BREAK_AFTER=1`、`MOCK_SLOW_SEND=1`）；⚠ 真实服务器未实测 |
| 404（errcode） | 本书的模拟接口 | 模拟接口不认识这个地址或方法（例如 `message/sendd`），返回 HTTP 200 + errcode 404，不检查 token | 对照官方文档检查接口名和方法。真实服务器不是这样：带假 token 时返回 40014，token 为空时返回 HTTP 404 空正文（B.9） | [7](ch07-check-result.md)、[附录 C](appendix-c-debugging.md) | 模拟接口 |

在 `dbo.NoticeSendLog` 里看到 -1 和 -99，两种都会被第 31 章的程序重发（重发条件是 `ErrCode IN (-1, -99, 40014, 42001, 45009)`）。看 `ErrMsg` 列能分清：-99 的 ErrMsg 是程序写的「网络错误：…」或「超时：…」（第 31 章起）。

## B.9 网络和 HTTP（没有 errcode）

请求没到接口，或者 .NET 在读返回之前就出错了。排查方法见 [附录 C](appendix-c-debugging.md) C.2 节。

| 现象 | 含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| HTTP 301，正文是 HTML | 服务器要求改用 https | 地址写成了 `http://`。token 已经明文走过一遍网络 | 地址一律写 `https://` | [1](ch01-what-is-app-message.md)、[4](ch04-trusted-ip.md) | ✅ 真实服务器 |
| HTTP 404，正文为空 | 接口不存在 | 接口名拼错，并且 token 是空的（`access_token=`）。带假 token 时真实服务器先报 40014，看不出拼错 | 打印 `(int)resp.StatusCode`，对照文档逐字检查地址 | [7](ch07-check-result.md) | ✅ 真实服务器 |
| `JsonException: The input does not contain any JSON tokens` | 正文是空的，解析不了 | POST 地址拼错，服务器回 404 空正文，`ReadFromJsonAsync` 读空正文时抛出 | 先 `ReadAsStringAsync` 看原文（附录 C.2） | [7](ch07-check-result.md) | 404 空正文 ✅ 真实服务器；这个异常第 7 章没有单独运行 |
| `HttpRequestException`（GET） | 状态码不是 2xx | `GetFromJsonAsync` 遇到非 2xx 直接抛出；`PostAsJsonAsync` 不抛 | 同上 | [5](ch05-access-token.md)、[7](ch07-check-result.md) | ⚠ 未单独实测 |
| `HttpRequestException: An error occurred while sending the request.` | 连接断了、连不上 | 网络断了、代理或防火墙拦了 `qyapi.weixin.qq.com`。第 30 章记成 -99 | 查网络；下次运行自动重发 | [30](ch30-notice-to-users.md)、[31](ch31-retry-and-recall.md) | 模拟接口（`MOCK_NET_BREAK_AFTER=1`）；⚠ 真实服务器未实测 |
| `TaskCanceledException` | `HttpClient` 超时（默认 100 秒） | 服务器回复慢。**不是** `HttpRequestException`，两个都要接。第 31 章起记成 -99 | 正式程序把 Timeout 设成 10–30 秒；重发时开重复消息检查 | [26](ch26-duplicate-check.md)、[31](ch31-retry-and-recall.md) | 模拟接口（`MOCK_SLOW_REPLY`、`MOCK_SLOW_SEND`）；⚠ 真实服务器未实测 |
| token 是空的没报错；`NullReferenceException`（堆栈里有 `JsonNode.op_Explicit`） | 按字段名取到了 null | 字段名写错（`expiresIn`）；字段不存在还用 `!` 取 | 字段名照抄文档；可能不存在的字段用 `$"{result[key]}"` | [5](ch05-access-token.md)、[7](ch07-check-result.md) | 模拟接口；⚠ 真实服务器未实测 |
| `InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.String'` | 类型转换不对 | 把数字字段（errcode）强转成 string | 用 `(int)` 取 errcode | [7](ch07-check-result.md) | 模拟接口；⚠ 真实服务器未实测 |
| PowerShell 里 curl 输出一张属性表 | `curl` 是 PowerShell 的别名 | 写的是 `curl`，不是 `curl.exe` | 写成 `curl.exe` | [1](ch01-what-is-app-message.md) | ⚠ 未实机验证 |

## B.10 数据库、编译和运行

### 数据库

SQL Server 的错误号全世界统一，中文版 Windows 上消息文字是中文，错误号不变。`SqlException` 后面括号里的 `0x80131904` 是所有 `SqlException` 共有的 HResult，要看的是错误号。

| 错误 | 含义 | 本书里什么情况会遇到 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| SqlException 4060 | 无法打开数据库 | `Database=` 写错（`WeComDemoo`），或库没建 | 核对库名 | [14](ch14-receivers-from-db.md) | ✅ 沙箱 SQL Server |
| SqlException 18456 | 登录失败 | SQL 登录的用户名或密码错；Windows 账号在 SQL Server 里没有登录名；放进任务计划程序后换了运行账号 | 核对连接串；给运行程序的账号建登录名并授权 WeComDemo；或改用 SQL 登录 | [14](ch14-receivers-from-db.md)、[32](ch32-scheduled-task.md) | ⚠ 未实测；任务计划程序里 ⚠ 未实机验证 |
| SqlException 208 `Invalid object name 'dbo.Employee'` | 表不存在 | 建表脚本执行到了 master 库 | 在 WeComDemo 里重新执行 | [14](ch14-receivers-from-db.md) | ⚠ 未实测 |
| SqlException 2627 `PK_Employee` | 违反主键约束 | 测试数据脚本执行了两次 | 不用重复执行；或先删再插 | [14](ch14-receivers-from-db.md) | ⚠ 未实测 |
| 将截断字符串或二进制数据 | 超过列宽 | Summary 超过 200 个字；ErrMsg 超过 500 个字 | 写库前截断；SQL 里 `LEFT(@ErrMsg, 500)` | [28](ch28-recall.md)、[30](ch30-notice-to-users.md) | ⚠ 未实测（SQL Server 标准行为） |
| `SqlException`、`SocketException (0x80004005)`，出在 `conn.Open()` | 连不上服务器 | 数据库服务器名写错、服务没启动 | 用 SSMS 能连上的服务器名原样抄进连接串 | [32](ch32-scheduled-task.md) | ✅ 沙箱实测 |
| `InvalidCastException`：`DBNull` 不能转成 `String` | 列值是 NULL | 直接 `(string)` 读可为空的 ToUser、ToParty | 先判断 `is DBNull` | [30](ch30-notice-to-users.md) | ✅ 沙箱实测 |
| `InvalidCastException`（tinyint 转 int） | `Status` 是 tinyint，读出来是 `byte` | 直接 `(int)reader["Status"]` | `Convert.ToInt32` | [31](ch31-retry-and-recall.md) | 第 31 章踩坑警告，未标实测 |
| 已有打开的与此 Command 相关联的 DataReader | 同一个连接上 reader 还开着 | 在 `while (reader.Read())` 里执行了别的命令 | 先读进 List，再循环 | [30](ch30-notice-to-users.md) | ⚠ 中文原文未实机验证 |
| 编译警告 NU1902、NU1903 | 间接依赖有已知漏洞 | 只装了 `Microsoft.Data.SqlClient` 7.1.1，间接引用了 Pkcs 9.0.18 | 再装 `System.Security.Cryptography.Pkcs` 10.0.16 | [14](ch14-receivers-from-db.md) | ✅ 沙箱实测 |

### 编译

| 错误 | 原因 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|
| CS1061 `'HttpClient' does not contain a definition for 'GetFromJsonAsync'`（或 `PostAsJsonAsync`） | 少了 `using System.Net.Http.Json;` | 加上 | [5](ch05-access-token.md)、[6](ch06-post-json.md) | ✅ 编译实测；中文版 VS 的文字 ⚠ 未实机验证 |
| CS0103 `The name 'JavaScriptEncoder' does not exist` | 少了 `using System.Text.Encodings.Web;` | 加上 | [6](ch06-post-json.md) | ✅ 编译实测 |
| warning CS8602 | 可能是 null | 多半是少了一次 errcode 检查 | [7](ch07-check-result.md) | ✅ 编译实测 |
| warning CS0219 `The variable '…' is assigned but its value is never used` | 变量定义了没用上：agentId 没写进请求体（第 8 章）、正文变量没放进 content（第 23 章） | 别忽略这条警告，它往往是唯一的提示 | [8](ch08-send-to-one.md)、[23](ch23-send-mpnews.md) | ✅ 编译实测 |
| CS0826 `No best type found for implicitly-typed array` | `new[]` 里几个匿名对象的字段不同，或顺序不同 | 改成 `new object[]` 或 `JsonArray` | [24](ch24-card-text-notice.md) | ✅ 编译器实测 |
| CS0126 | 顶级语句里有了 `return 数字;`，其他 `return;` 也必须带数字 | 所有 `return` 都写数字 | [32](ch32-scheduled-task.md) | 第 32 章正文和踩坑警告，未标实测 |

### 运行：任务计划程序的「上次运行结果」（第 32 章）

| 结果 | 含义 | 处理办法 | 实测 |
|---|---|---|---|
| 操作成功完成。(0x0) | 程序退出码 0。个别通知失败也算 0 | 0x0 但员工说没收到：看日志里的 81013、invaliduser | 模拟接口；⚠ 真实服务器未实测；界面 ⚠ 未实机验证 |
| (0x1) | 第 32 章约定：环境变量没设，或取 token 失败（日志里 40013、40001、60020 等） | 看日志最后一行，按 B.2 处理 | ✅ 沙箱实测、✅ 真实服务器（40013）；任务计划程序 ⚠ 未实机验证 |
| (0x2) | 第 32 章练习 1 约定：程序跑完了，但有通知最后仍然失败 | 看日志里列出的通知编号 | ⚠ 未实机验证 |
| (0xE0434352) | .NET 程序因为没处理的异常崩溃（Linux 沙箱里退出码是 134） | 日志里找「程序异常结束」和异常信息 | ✅ 沙箱实测（Linux）；⚠ Windows 未实机验证 |
| (0x41301)、(0x41303) | 任务正在运行；任务尚未运行 | 等它跑完；检查触发器 | ⚠ 未实机验证 |
| 不是 0x0，也没有日志文件 | 日志文件夹没有写权限，或者程序根本没启动 | 给运行账号 logs 文件夹的修改权限；装 .NET 10 运行时 | ⚠ 未实机验证 |

## B.11 errcode 是 0，却有人没收到

这一类没有错误码，接口照样返回 0。程序只看 errcode 会以为全部发成功了。

| 情况 | 返回里看得出来吗 | 本书怎样说 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| touser 里有人不在可见范围、账号不存在、已离职 | 能：`invaliduser` 里有他（统一小写）。三种原因返回一模一样 | 官方：部分接收人无效时发送仍然执行，返回无效的部分 | 按第 13 章 13.6 节逐个对照；记日志；不要整批重发 | [13](ch13-invalid-receivers.md)、[3](ch03-visibility.md)、[7](ch07-check-result.md) | 模拟接口；⚠ 真实服务器未实测 |
| 在可见范围内但没有基础接口许可 | 能：`unlicenseduser` | 官方许可文档讲的是服务商的应用；自建应用一般不会遇到（⚠ 未核实） | 告诉管理员联系服务商 | [13](ch13-invalid-receivers.md) | 模拟接口（`MOCK_UNLICENSED`）；⚠ 真实服务器未实测 |
| toparty、totag 里有无效的部门、标签 | 能：`invalidparty`、`invalidtag` | 部门已删除、不在可见范围；标签被删除 | 后台核对 ID | [10](ch10-send-to-party.md)、[11](ch11-send-to-tag.md) | 模拟接口；⚠ 真实服务器未实测 |
| **标签里有人不在可见范围** | **不能**：invaliduser、invalidtag 都是空的 | ⚠ 模拟接口的规则：标签里范围外的成员不收消息，也不列进 invaliduser。官方没写标签成员怎样算 | 用标签、部门发送时，返回结果不能证明每个人都收到了。后台核对标签成员和可见范围 | [11](ch11-send-to-tag.md)、[25](ch25-card-news-notice.md) | 模拟接口；⚠ 真实服务器未实测 |
| 按部门、标签选中的人没有许可 | 可能不能 | 官方说 toparty、totag 里基础账号失效的成员收不到消息（模拟接口会列进 unlicenseduser） | unlicenseduser 为空不代表人人都收到 | [13](ch13-invalid-receivers.md) | 模拟接口；⚠ 真实服务器未实测 |
| 下级部门的人说没收到 | 不能 | 发给部门是否包含下级部门，官方没写；模拟接口按包含处理 | toparty 里把下级部门也写上，例如 `2\|3` | [10](ch10-send-to-party.md) | ⚠ 未实测 |
| `@all` 发了，有人说没收到 | 不能 | `@all` 只发给可见范围内的人，范围外的人本来就不是「应用的成员」，不会列出来 | 看后台的可见范围 | [12](ch12-send-to-all.md)、[3](ch03-visibility.md) | 模拟接口；⚠ 真实服务器未实测 |
| `@all` 和账号混写（`@all\|lisi`） | 能：invaliduser 里是 `@all` | ⚠ 模拟接口的规则：混在名单里的 `@all` 被当成一个不存在的账号，只有李四收到 | touser 只写 `@all` 一个值 | [12](ch12-send-to-all.md) | 模拟接口；⚠ 真实服务器未实测 |
| **同一成员一分钟内收到同一应用超过 30 条（或一小时超过 1000 条）** | **不能** | 官方：超过部分被丢弃不下发，接口不报错。模拟接口日志里打印 `[丢弃]` | 合并成汇总；同一个人每条之间隔 2 秒以上；用 `dbo.MessageLog` 按「人 + 分钟」统计（第 29 章 29.5 节） | [29](ch29-send-limits.md)、[1](ch01-what-is-app-message.md)、[7](ch07-check-result.md)、[8](ch08-send-to-one.md)、[30](ch30-notice-to-users.md) | 每分钟 30 条：模拟接口（第 29 章）；⚠ 真实服务器未实测。每小时 1000 条 ⚠ 未实测 |
| **重复检查把后一条挡掉了** | **不能**：模拟接口返回 errcode 0 和第一次的 msgid | 开了 `enable_duplicate_check`，间隔内请求 JSON 一字不差（标题、内容、接收人都一样）的第二条不投递。真实服务器被拦下时返回什么，官方没写 | 不同业务的通知在内容里带上日期或编号；告警类消息不开检查或间隔设短 | [26](ch26-duplicate-check.md)、[31](ch31-retry-and-recall.md) | 模拟接口；⚠ 真实服务器未实测 |
| 文本超过 2048 字节 | 不能 | 官方：超过将截断。接收人看到半截消息 | 用 `GetByteCount` 检查，约 680 个汉字以内 | [15](ch15-send-text.md)、[30](ch30-notice-to-users.md) | 模拟接口；⚠ 真实服务器的截断位置未实测 |
| 应用设置了「在微工作台中始终进入主页」，员工在微信里看 | 不能 | 官方：微信端只收文本消息，限 20 字节，其他类型变成提示 | 关键信息放第一行开头 | [15](ch15-send-text.md)、[29](ch29-send-limits.md) | ⚠ 未实机验证 |
| 客户端太旧、用微工作台 | 不能 | markdown、模板卡片在微工作台不显示；模板卡片要 3.1.6 及以上 | 重要通知改用文本或文本卡片 | [16](ch16-send-markdown.md)、[24](ch24-card-text-notice.md) | ⚠ 未实机验证 |

显示不对但收到了的情况（标题少一截、图片不显示、文件名是问号、`$userName=…$` 原样显示）见各章「出错了怎么办」：[第 17](ch17-send-textcard.md)、[18](ch18-send-news.md)、[21](ch21-send-file.md)、[27](ch27-id-trans.md) 章。

## B.12 本附录收录了多少

| 小节 | 企业微信 errcode | 其他 |
|---|---|---|
| B.2 凭证、应用和 IP | 12 | |
| B.3 接收人 | 10（含建标签用的 40071、40072） | |
| B.4 消息内容 | 11 | |
| B.5 素材 | 6 | 3 个没有错误码的坑 |
| B.6 撤回 | 2（42052、40058；40035 已在 B.4 计入） | 2 种现象 |
| B.7 频率 | 1 | 人次用完 |
| B.8 | -1 | 本书的 -99、模拟接口的 404 |
| B.9、B.10 | | 网络和 HTTP 9 种，数据库 10 种，编译 6 种，任务计划程序 6 种 |
| B.11 | | 返回 0 却有人没收到 13 种 |

企业微信的 errcode 一共 43 个（含 -1）。✅ 真实服务器实测过的是 40013、40014、41001、41002、41004 五个，其余都要真实企业才能触发。

---

> 返回 [目录](../README.md)
