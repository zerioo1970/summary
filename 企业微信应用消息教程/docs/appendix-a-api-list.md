# 附录 A 接口速查表

> 返回 [目录](../README.md)

这个附录把全书用到的接口列在一起：真实服务器的 `gettoken`、`message/send`、`message/recall`、`media/upload` 四个，加上只有本书模拟接口才有的 `mock/messages`。写程序时用它查地址、方法、主要参数、返回字段、限制和在哪一章讲过。`message/send` 按 msgtype 再分一张表。

![本书用到的接口和章节](images/appendix-a-01-接口和章节.png)

图里实线框是真实服务器的接口，虚线框是模拟接口专用的调试接口。箭头是一个程序里调用的先后顺序。

## A.1 怎样用这张表

- 「地址」省略了前缀 `https://qyapi.weixin.qq.com/cgi-bin/`。程序里把前缀写在 `HttpClient` 的 `BaseAddress` 里，相对地址开头不带 `/`（[第 5 章](ch05-access-token.md)）。
- 除 `gettoken` 外，地址都要带 `?access_token=ACCESS_TOKEN`。token 只能放在地址里，放进请求体返回 41001（[第 6 章](ch06-post-json.md)，✅ 真实服务器）。
- 「方法」是 GET 时参数全在地址里；是 POST 时请求体是 JSON，用 `PostAsJsonAsync(地址, 匿名对象, json)` 发（[第 6 章](ch06-post-json.md)）。`media/upload` 例外，请求体是 multipart（[第 19 章](ch19-upload-media.md)）。
- 「主要参数」只列本书用到的，不含 `access_token`。完整参数以各章「接口原始格式」一节和官方文档为准。
- 「章节」里第一个链接是详细讲这个接口的那一章，后面是另外用到它的章节。
- 所有接口都有三个前提：用「通知助手」的 Secret 取 token（[第 2 章](ch02-create-app.md)）；接收人在应用的可见范围内（[第 3 章](ch03-visibility.md)）；运行程序的电脑的公网 IP 在应用的企业可信IP里（[第 4 章](ch04-trusted-ip.md)）。
- 官方文档链接后面的内容都是转述（内容已转述），以官方页面为准。2026-12 用 `tools/doc.py` 抓取核对。

## A.2 凭证：`gettoken`

| 项目 | 内容 |
|---|---|
| 地址、方法 | `gettoken?corpid=ID&corpsecret=SECRET`，GET |
| 主要参数 | `corpid` 企业 ID；`corpsecret` 应用的 Secret（参数名不是 `secret`）。官方说明应用必须是启用状态 |
| 返回字段 | `errcode`、`errmsg`、`access_token`（最长 512 字节，存起来时至少留 512 字节）、`expires_in`（正常是 7200 秒）。出错时只有 `errcode` 和 `errmsg` |
| 用途 | 用企业 ID 和 Secret 换 access_token，后面每个接口都要用 |
| 限制 | 不要频繁调用，会被频率拦截；每个应用的 token 互相独立；企业微信可能让 token 提前失效，不要把 7200 写死。45009 的帮助写明：Secret 错误多次会让同一个 IP 被禁用一小时 |
| 检查顺序 | 真实服务器先查参数齐不齐（41004、41002），再查企业 ID（40013），✅ 真实服务器实测；企业 ID 对了才轮到 Secret（40001，⚠ 未实测）。它**不检查** AgentId、可见范围（[第 2 章](ch02-create-app.md)） |
| 章节 | [第 5 章](ch05-access-token.md)；企业 ID 和 Secret 从哪里来见 [第 2 章](ch02-create-app.md)；不带参数调它、从报错里读 from ip 见 [第 4 章](ch04-trusted-ip.md)；第 8 章起每个程序开头都调一次 |
| 官方文档 | [获取 access_token 91039](https://developer.work.weixin.qq.com/document/path/91039) |

## A.3 发送：`message/send` 的公共部分

地址 `message/send?access_token=ACCESS_TOKEN`，方法 POST，请求体 JSON。每种 msgtype 的请求体都由「公共字段 + 一个和 msgtype 同名的对象」组成，同名对象见 A.4。

### 公共参数

| 参数 | 必填 | 说明 | 章节 |
|---|---|---|---|
| `touser` | 三选一 | 成员账号，多个用 `\|` 分隔，最多 1000 个；写 `@all` 表示应用的全部成员（就是可见范围内的人） | [8](ch08-send-to-one.md)、[9](ch09-send-to-many.md)、[12](ch12-send-to-all.md) |
| `toparty` | 三选一 | 部门 ID，`\|` 分隔，最多 100 个；`touser` 是 `@all` 时忽略 | [10](ch10-send-to-party.md) |
| `totag` | 三选一 | 标签 ID，`\|` 分隔，最多 100 个；`touser` 是 `@all` 时忽略 | [11](ch11-send-to-tag.md) |
| `msgtype` | 是 | 消息类型，全小写，见 A.4 | [8](ch08-send-to-one.md)、[15](ch15-send-text.md)～[25](ch25-card-news-notice.md) |
| `agentid` | 是 | 应用的 AgentId，**整数** | [2](ch02-create-app.md)、[8](ch08-send-to-one.md) |
| 和 msgtype 同名的对象 | 是 | 例如 `text = new { content = "…" }` | A.4 |
| `safe` | 否 | 0 可对外分享（默认）；1 不能分享、内容显示水印；2 仅限企业内分享（只有 mpnews）。哪些类型有这个参数见 A.4 | [21](ch21-send-file.md)、[23](ch23-send-mpnews.md) |
| `enable_id_trans` | 否 | 0 否 1 是，默认 0。开启后 `$userName=lisi$` 这类写法显示成姓名 | [27](ch27-id-trans.md) |
| `enable_duplicate_check` | 否 | 0 否 1 是，默认 0。开启后同样内容（整个请求 JSON）的消息在间隔内不重复收到 | [26](ch26-duplicate-check.md)、[31](ch31-retry-and-recall.md) |
| `duplicate_check_interval` | 否 | 重复检查的间隔秒数，默认 1800，最长 4 小时（14400 秒）。只写它不写开关，等于没开 | [26](ch26-duplicate-check.md) |

`touser`、`toparty`、`totag` 不能同时为空，可以同时写，写了几种就按几种合起来算接收人（[第 10 章](ch10-send-to-party.md) 10.6 节）。

### 返回字段

| 字段 | 说明 | 章节 |
|---|---|---|
| `errcode`、`errmsg` | 0 和 ok 表示请求被接受。程序只按 errcode 判断，不按 errmsg 的文字判断 | [7](ch07-check-result.md) |
| `invaliduser` | 无效的账号，`\|` 分隔。官方写明返回包里的账号统一转成小写 | [7](ch07-check-result.md)、[9](ch09-send-to-many.md)、[13](ch13-invalid-receivers.md) |
| `invalidparty`、`invalidtag` | 无效的部门 ID、标签 ID | [10](ch10-send-to-party.md)、[11](ch11-send-to-tag.md) |
| `unlicenseduser` | 在可见范围内、但没有基础接口许可（含已过期）的账号 | [13](ch13-invalid-receivers.md) |
| `msgid` | 这一次请求的消息 ID，几个人共用一个。只在这次返回里出现，撤回时要用，发送后马上存下来 | [8](ch08-send-to-one.md)、[28](ch28-recall.md) |
| `response_code` | 只有按钮交互型、投票选择型、多项选择型卡片，以及填了 `action_menu` 的文本通知型、图文展示型卡片才返回，用来更新卡片。本书正文用不到 | [附录 D](appendix-d-callback.md) |

成功时 `invaliduser` 等四个字段是否总出现，真实服务器 ⚠ 未实测。本书的写法 `$"{result["invaliduser"]}"` 把「字段不存在」和「空字符串」当成一样处理（[第 7 章](ch07-check-result.md)）。部分接收人无效时发送照常执行、errcode 是 0；全部无效时返回 81013（官方写明）。

官方文档：[发送应用消息 90236](https://developer.work.weixin.qq.com/document/path/90236)。

## A.4 `message/send` 各 msgtype 一览

「safe」「id 转译」「重复检查」三列按 90236 里各类型的参数表核对（2026-12）：参数表里有这个参数写「有」，没有写「无」。safe 一列和 [第 21 章](ch21-send-file.md) 21.4 节的核对表一致。

| msgtype | 中文名 | 同名对象里的必填字段 | 长度和个数限制（超了怎样） | safe | id 转译 | 重复检查 | 章节 |
|---|---|---|---|---|---|---|---|
| `text` | 文本 | `content` | content 最长 2048 **字节**，超出部分截断、不报错；换行写 `\n`，可以放 `<a>` 链接 | 有，0/1 | 有（content） | 有 | [15](ch15-send-text.md)；第一次出现在 [8](ch08-send-to-one.md) |
| `markdown` | markdown | `content` | 最长 2048 字节，必须 UTF-8；超了怎样文档没写（模拟接口返回 45002，⚠ 真实服务器未实测）；只支持语法子集；微工作台不显示 | 无 | 无 | 有 | [16](ch16-send-markdown.md) |
| `textcard` | 文本卡片 | `title`、`description`、`url` | title 128 **字符**、description 512 **字符**，超了截断；url 最长 2048 字节，要带 http/https；`btntxt` 可选，默认「详情」，最多 4 个字 | 无 | 有（title、description） | 有 | [17](ch17-send-textcard.md) |
| `news` | 图文 | `articles`（1～8 条），每条 `title` 必填；`url` 和小程序（`appid`+`pagepath`）必须填一个 | title 128 **字节**、description 512 字节，超了截断；url、picurl 最长 2048 字节；picurl 支持 JPG、PNG，大图 1068×455、小图 150×150 效果较好 | 无（填 1 时全局错误码有 40074） | 有（title、description） | 有 | [18](ch18-send-news.md) |
| `image` | 图片 | `media_id`（`type=image` 上传） | 素材 10MB，JPG、PNG | 有，0/1 | 无 | 有 | [20](ch20-send-image.md) |
| `file` | 文件 | `media_id`（`type=file` 上传） | 素材 20MB；接收人看到的文件名由上传时的 filename 决定；safe=1 只支持 txt、pdf、doc、docx、ppt、pptx、xls、xlsx、xml、jpg、jpeg、png、bmp、gif 14 种 | 有，0/1 | 无 | 有 | [21](ch21-send-file.md) |
| `voice` | 语音 | `media_id`（`type=voice` 上传） | 素材 2MB，只支持 AMR，不超过 60 秒 | 无 | 无 | 有 | [22](ch22-send-voice-video.md) |
| `video` | 视频 | `media_id`（`type=video` 上传） | 素材 10MB，MP4；`title` 128 字节、`description` 512 字节，超了截断 | 有，0/1 | 无 | 有 | [22](ch22-send-voice-video.md) |
| `mpnews` | 图文（正文存在企业微信） | `articles`（1～8 篇），每篇 `title`、`thumb_media_id`、`content` | title 128 字节、digest 512 字节，超了截断；author 64 字节；content 支持 HTML，不超过 666K 字节（K 是 1000 还是 1024 ⚠ 未核实）；封面要先上传 | 有，0/1/2（唯一支持 2） | 有（title、digest、content） | 有 | [23](ch23-send-mpnews.md) |
| `template_card` + `text_notice` | 文本通知型卡片 | `card_type`、`card_action`；`main_title.title` 和 `sub_title_text` 至少填一个 | 文字长度都是「建议不超过」（如 main_title.title 36 个字），超了怎样 ⚠ 未核实；horizontal_content_list 最多 6 项，jump_list 最多 3 个；企业微信 3.1.6 及以上，微工作台不显示 | 无 | 有（source.desc、main_title、sub_title_text 等） | 有 | [24](ch24-card-text-notice.md) |
| `template_card` + `news_notice` | 图文展示型卡片 | `card_type`、`main_title.title`、`card_action`；`card_image` 和 `image_text_area` 必填一个 | `card_image.aspect_ratio` 要大于 1.3、小于 2.25，不填默认 1.3；vertical_content_list 最多 4 项；其余同上 | 无 | 有（同上） | 有 | [25](ch25-card-news-notice.md) |
| `miniprogram_notice` | 小程序通知 | `appid`、`title` | 只允许绑定了小程序的应用发送；**不支持 `@all`**；title、description 4～12 个汉字；content_item 最多 10 个 | 无 | 有 | 有 | 正文不讲，见 [附录 D](appendix-d-callback.md) |
| `template_card` + `button_interaction`、`vote_interaction`、`multiple_interaction` | 按钮交互型、投票选择型、多项选择型卡片 | 见附录 D | 应用要配置回调接口才能发 | 无 | 有 | 有 | 正文不讲，见 [附录 D](appendix-d-callback.md) |

几点说明：

| 说明 | 依据 |
|---|---|
| textcard 的长度单位写的是「字符」，news、video、mpnews 写的是「字节」，官方原文两处就不一样，服务器实际怎样算 ⚠ 未核实。保守的做法是都按字节算 | [第 17 章](ch17-send-textcard.md)、[第 18 章](ch18-send-news.md) |
| safe 一列写「无」的类型，填了 `safe = 1` 是被忽略还是报错 ⚠ 未实测，只有 news 在全局错误码里有专门的 40074。模拟接口对 news 返回 40074，对其他类型照常成功 | [第 21 章](ch21-send-file.md) |
| id 转译：90236 正文说支持八种消息类型（还提到任务卡片、模版消息），附录「id转译说明」的表列了七种。本书以附录表格为准；markdown 不在其中 | [第 27 章](ch27-id-trans.md) |
| 重复检查：每种类型的参数表都有这两个参数。被拦下的那次返回什么，官方没写（模拟接口返回 errcode 0 和第一次的 msgid，⚠ 真实服务器未实测） | [第 26 章](ch26-duplicate-check.md) |
| `image`、`file`、`voice`、`video`、`mpnews` 用到的 media_id 3 天内有效，上传的 `type` 要和 msgtype 对应。本书的做法是上传和发送写在同一个程序里 | [第 19 章](ch19-upload-media.md)、[第 20 章](ch20-send-image.md) |
| 应用设置了「在微工作台中始终进入主页」时，微信端只能收文本消息，长度限 20 字节，其他类型变成一条提示 | 90236；[第 15 章](ch15-send-text.md) |

## A.5 撤回：`message/recall`

| 项目 | 内容 |
|---|---|
| 地址、方法 | `message/recall?access_token=ACCESS_TOKEN`，POST |
| 主要参数 | 请求体 `{ "msgid": "…" }`，msgid 是发送时返回的那个 |
| 返回字段 | `errcode`、`errmsg` |
| 用途 | 撤回 24 小时内用 `message/send` 发出的消息。一个 msgid 对应整次发送，撤回就是所有接收人那里一起撤回 |
| 限制 | 24 小时从发送时算，超过返回 42052（全局错误码）；只能撤回企业微信端的消息，微信插件端的不支持；没有「按内容、按时间查 msgid」的接口，msgid 只能自己存。token 要用发消息的那个应用的（用别的应用的会怎样 ⚠ 未实测，见附录 B 的 40058） |
| 章节 | [第 28 章](ch28-recall.md)（存 msgid 的 `dbo.MessageLog` 表）；[第 31 章](ch31-retry-and-recall.md) 31.3 节按发送记录撤回；[第 1 章](ch01-what-is-app-message.md)练习 2 用假 token 调过一次 |
| 官方文档 | [撤回应用消息 94867](https://developer.work.weixin.qq.com/document/path/94867) |

## A.6 上传：`media/upload`

| 项目 | 内容 |
|---|---|
| 地址、方法 | `media/upload?access_token=ACCESS_TOKEN&type=TYPE`，POST，multipart/form-data |
| 主要参数 | 地址上的 `type`：image、voice、video、file；请求体里文件那一部分的名字必须是 `media`，头里应包含 `filename`、`filelength`、`content-type`。不需要 AgentId |
| 返回字段 | `errcode`、`errmsg`（成功时是**空字符串**，不是 ok）、`type`、`media_id`、`created_at`（文档示例里是字符串形式的时间戳） |
| 用途 | 上传临时素材，换 media_id，发图片、语音、视频、文件和 mpnews 封面前都要先上传 |
| 限制 | 文件必须**大于** 5 个字节；image 10MB（JPG、PNG）；voice 2MB（AMR，不超过 60 秒）；video 10MB（MP4）；file 20MB；media_id 3 天内有效，同一企业的应用之间可以共享。全局错误码 45001 写的是图片、音频不超过 5M，和上传文档不一致；本书以上传文档为准，5M 的差异 ⚠ 未核实（见附录 B） |
| 章节 | [第 19 章](ch19-upload-media.md)；图片 [第 20 章](ch20-send-image.md)，文件和中文文件名 [第 21 章](ch21-send-file.md)，语音视频 [第 22 章](ch22-send-voice-video.md)，mpnews 封面 [第 23 章](ch23-send-mpnews.md) |
| 官方文档 | [上传临时素材 90253](https://developer.work.weixin.qq.com/document/path/90253) |

## A.7 只有模拟接口才有：`mock/messages`

**真实服务器没有这个接口。** 它是本书模拟接口（`tools/mock/h_50_message.py`）为了调试加的，用来看「模拟接口实际投递给了谁」。

| 项目 | 内容 |
|---|---|
| 地址、方法 | `mock/messages`，GET，**不需要** access_token。程序连模拟接口时，相对于 BaseAddress 写 `"mock/messages"` 就行 |
| 返回 | `{"errcode": 0, "errmsg": "ok", "messages": [{"msgid": "…", "msgtype": "text", "to": ["zhangsan"], "recalled": false}]}`，列出模拟接口这次启动以来收到的每一条消息、实际接收人和是否已撤回 |
| 用途 | 验证可见范围、部门、标签、`@all` 算出来的接收人。真实企业里只能在手机上看，或者去管理后台看可见范围 |
| 章节 | [第 12 章](ch12-send-to-all.md)练习 1（看 `@all` 在三种可见范围下发给了谁）。连真实服务器时程序会在这一行出错 |
| 实测 | 模拟接口实测（2026-12-17，curl）；⚠ 真实服务器未实测 |

模拟接口每次启动数据都重新开始，`mock/messages` 只能看到这一次启动以来的消息。怎样在自己电脑上运行模拟接口见 [附录 C](appendix-c-debugging.md) C.5 节。

### 正文提到、但没有调用的接口

| 接口 | 在哪一章提到 | 为什么没用 |
|---|---|---|
| `agent/get`（获取应用，90227） | [第 3 章](ch03-visibility.md) | 可以读出应用的可见范围，模拟接口没有实现，未实测 |
| `department/list`（获取部门列表） | [第 10 章](ch10-send-to-party.md) | 查部门 ID，本书在后台查 |
| `tag/list`（获取标签列表） | [第 11 章](ch11-send-to-tag.md) | 查标签 ID，本书在后台查 |
| `appchat/create`、`appchat/send`、群机器人 `webhook/send` | [第 1 章](ch01-what-is-app-message.md) | 和应用消息对照用，属于另外两种发消息的方式 |
| `message/update_template_card`（更新模版卡片消息，94888）、`getcallbackip` | [附录 D](appendix-d-callback.md) | 需要回调，正文不讲 |

## A.8 发送限制汇总

| 限制 | 内容 | 超了怎样 | 章节 | 官方文档 |
|---|---|---|---|---|
| 每个应用每天 | 不超过「企业账号上限数 × 200」人次。一次发给 1000 人算 1000 人次；上限 500 人的企业每个应用每天 10 万人次 | 返回什么文档没写（⚠ 未核实）；按天拦截的屏蔽到第二天 | [29](ch29-send-limits.md)、[12](ch12-send-to-all.md) | 90236、90312 |
| 同一个应用发给同一个成员 | 每分钟不超过 30 次，每小时不超过 1000 次 | **超出的被丢弃，接口照样返回 0** | [29](ch29-send-limits.md)、[30](ch30-notice-to-users.md) | 90236、90312 |
| 一次请求的接收人 | touser 最多 1000 个，toparty、totag 各最多 100 个 | 40032、82002、82003（全局错误码） | [9](ch09-send-to-many.md)、[10](ch10-send-to-party.md)、[11](ch11-send-to-tag.md) | 90236、90313 |
| 文本长度 | text 的 content 最长 2048 字节 | 截断，不报错 | [15](ch15-send-text.md) | 90236 |
| 基础频率 | 每个企业调用单个接口每分钟 1 万次、每小时 15 万次；每个 IP 每分钟 2 万次。**发消息不计入基础频率** | 45009；按分钟拦截屏蔽 60 秒 | [29](ch29-send-limits.md) | 90312 |
| 调用时间 | 很多企业在每小时的 0 分、30 分推送，官方建议避开 | 投递可能不及时 | [29](ch29-send-limits.md)、[32](ch32-scheduled-task.md)（定在 8:05） | 90236 |
| 撤回 | 24 小时内 | 42052 | [28](ch28-recall.md) | 94867、90313 |
| 素材 | media_id 3 天有效；大小见 A.6 | 40007、45001 等 | [19](ch19-upload-media.md) | 90253 |
| 重复检查 | 间隔默认 1800 秒，最长 4 小时 | 超过 14400 时报错还是按 4 小时算，文档没写（⚠ 未实测） | [26](ch26-duplicate-check.md) | 90236 |
| `response_code` | 72 小时内有效，只能用一次 | 本书不涉及 | [附录 D](appendix-d-callback.md) | 90236、94888 |

## A.9 我要做 X，看第几章

| 我要做 | 看 | 用到的接口 |
|---|---|---|
| 弄清应用消息和群聊、群机器人的区别 | [第 1 章](ch01-what-is-app-message.md) | 无 |
| 建应用、拿 AgentId 和 Secret | [第 2 章](ch02-create-app.md) | 无（后台操作） |
| 决定谁能收到 | [第 3 章](ch03-visibility.md) | 无（后台操作） |
| 解决 60020 | [第 4 章](ch04-trusted-ip.md) | `gettoken`（查 from ip） |
| 取 access_token | [第 5 章](ch05-access-token.md) | `gettoken` |
| 发 POST、读 JSON、中文不转义 | [第 6 章](ch06-post-json.md) | `message/send` |
| 判断有没有发成功 | [第 7 章](ch07-check-result.md)；[附录 B](appendix-b-errcodes.md)、[附录 C](appendix-c-debugging.md) | 任意 |
| 发给一个人、多个人、部门、标签、所有人 | [第 8](ch08-send-to-one.md)、[9](ch09-send-to-many.md)、[10](ch10-send-to-party.md)、[11](ch11-send-to-tag.md)、[12](ch12-send-to-all.md) 章 | `message/send` |
| 处理 invaliduser、81013 | [第 13 章](ch13-invalid-receivers.md) | `message/send` |
| 从员工表读接收人 | [第 14 章](ch14-receivers-from-db.md) | `message/send` |
| 发文字、markdown、文本卡片、图文 | [第 15](ch15-send-text.md)、[16](ch16-send-markdown.md)、[17](ch17-send-textcard.md)、[18](ch18-send-news.md) 章 | `message/send` |
| 发图片、文件、保密文件、语音、视频、mpnews | [第 19](ch19-upload-media.md)～[23](ch23-send-mpnews.md) 章 | `media/upload`、`message/send` |
| 发模板卡片 | [第 24](ch24-card-text-notice.md)、[25](ch25-card-news-notice.md) 章 | `message/send` |
| 防止重复发送、消息里显示姓名 | [第 26](ch26-duplicate-check.md)、[27](ch27-id-trans.md) 章 | `message/send` |
| 撤回 | [第 28 章](ch28-recall.md)、[第 31 章](ch31-retry-and-recall.md) | `message/recall` |
| 批量发送不被丢弃 | [第 29 章](ch29-send-limits.md) | `message/send` |
| 通知表 → 发送 → 发送记录，失败重发，定时运行 | [第 30](ch30-notice-to-users.md)、[31](ch31-retry-and-recall.md)、[32](ch32-scheduled-task.md) 章 | `gettoken`、`message/send`、`message/recall` |
| 在自己电脑上运行模拟接口 | [附录 C](appendix-c-debugging.md) C.5 | 全部，加 `mock/messages` |
| 接收员工回复、按钮卡片 | [附录 D](appendix-d-callback.md) | 回调、`message/update_template_card` |

---

> 返回 [目录](../README.md)
