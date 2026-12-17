# 附录 D 用时再查

> 返回 [目录](../README.md)

正文第 1–32 章只讲「程序发、员工收」这一个方向。这个附录简介四样正文没讲的功能：接收员工的回复（回调）、需要回调的三种模板卡片、用 `response_code` 更新卡片、小程序通知消息。它们有一个共同点：**都要在企业微信之外再准备一样东西**（一个一直在线的网站，或者一个关联的小程序）。每项讲是什么、用在什么场景、需要什么条件、官方文档在哪，不给完整代码。

内容按官方文档转述（2026-12 用 `tools/doc.py` 抓取核对，内容已转述），本书没有实测，标 ⚠ 的地方未核实或未实机验证。

| 功能 | 正文哪里提到 | 需要什么 | 本附录 |
|---|---|---|---|
| 接收员工在应用里发的消息、点菜单等事件 | [第 1 章](ch01-what-is-app-message.md)、[第 32 章](ch32-scheduled-task.md) | 回调地址（公网能访问的网站）、Token、EncodingAESKey | D.1 |
| 按钮交互型、投票选择型、多项选择型卡片；卡片右上角菜单 `action_menu` | [第 17 章](ch17-send-textcard.md)、[第 24 章](ch24-card-text-notice.md)、[第 25 章](ch25-card-news-notice.md) | 回调地址 | D.2 |
| `response_code` 和更新模板卡片接口 | [第 7 章](ch07-check-result.md)、[第 8 章](ch08-send-to-one.md)、[第 24 章](ch24-card-text-notice.md) | 上面那几种卡片 | D.3 |
| 小程序通知消息 | [第 1 章](ch01-what-is-app-message.md)、[第 12 章](ch12-send-to-all.md) | 应用关联了小程序 | D.4 |

![回调：企业微信反过来调你的网址](images/appendix-d-01-回调的来回.png)

蓝框是正文的方向：你的程序调企业微信。橙框是回调：企业微信把员工的操作推到你的网址，你的网站在几秒内回答。下面的表是企业微信发来的两种请求。

## D.1 接收用户回复：回调 URL、Token、EncodingAESKey

### 是什么

回调（callback，企业微信主动调用你提供的网址，把事件推给你）。在应用的管理后台开启「接收消息」以后，员工在应用会话里发的消息、点的菜单、进入应用、点卡片按钮这些事件，企业微信会用 HTTP 请求推到你填的 URL。你的服务器收到后可以直接在响应里回一条消息（被动回复），也可以先回空、以后再用 `message/send` 主动发。

### 用在什么场景

| 场景 | 例子 |
|---|---|
| 员工回复关键词，程序按关键词处理 | 回复「1」确认收到通知，程序在通知表里记一笔 |
| 点应用菜单触发任务 | 点「我的待办」，程序查数据库回一条汇总 |
| 卡片上点按钮、投票 | D.2 的三种卡片 |
| 通讯录变化时实时同步 | 成员、部门变更事件（不在本书范围） |

只要通知、不需要知道员工做了什么，就不需要回调。本书第 30–32 章的「通知表 → 发送 → 发送记录」都不需要。

### 需要什么条件

| 条件 | 说明 | 官方文档 |
|---|---|---|
| 一个公网能访问的网址 | 企业微信从外网调它。支持 http 或 https，官方建议 https。它是一个一直在线的网站（ASP.NET 网站、IIS 上的一个页面都可以），不是本书这种跑完就退出的控制台程序 | [90238](https://developer.work.weixin.qq.com/document/path/90238) |
| 同时支持 GET 和 POST | GET 用来验证 URL，POST 用来接收业务数据 | [90930](https://developer.work.weixin.qq.com/document/path/90930) |
| 在应用详情页配置三个参数 | 应用详情 →「接收消息」→「设置API接收」，填 URL、Token、EncodingAESKey，选要接收的事件（⚠ 界面未实机验证）。数据格式默认 XML，也可以设成 JSON | [90238](https://developer.work.weixin.qq.com/document/path/90238) |
| 防火墙放行企业微信的 IP | 回调从特定 IP 段发出。用 `getcallbackip` 接口取 IP 段，官方建议每天拉一次，IP 段可能变 | [90930](https://developer.work.weixin.qq.com/document/path/90930) |
| 域名的其他要求 | 回调 URL 的域名是否要备案、是否要和企业主体有关联，抓取的这几篇文档里没写，⚠ 未核实，以后台配置页的提示为准 | |

### 三个参数各管什么

| 参数 | 是什么 | 用来做什么 |
|---|---|---|
| URL | 你的回调服务地址 | 企业微信往这里推消息和事件 |
| Token | 你自定义的字符串，英文或数字，最长 32 位 | 算签名，确认请求确实来自企业微信、内容没被改过。URL 是公开的，谁都能往里推数据，靠签名区分真假 |
| EncodingAESKey | 你自定义的字符串，固定 43 位，从 a-z、A-Z、0-9 里选 | 加解密消息内容。它是 AES 密钥的 Base64 编码：`AESKey = Base64_Decode(EncodingAESKey + "=")`，解出来是 32 字节 |

和熟悉的做法对照：Token 的作用像 WebForm 里提交表单时校验的一个只有双方知道的口令；EncodingAESKey 像数据库连接串加密用的密钥，传输的内容本身也被加密了。

### 来回的过程

| 步骤 | 企业微信发来什么 | 你的服务器要做什么 |
|---|---|---|
| ① 保存配置时验证 URL | GET 请求，地址上带 `msg_signature`、`timestamp`、`nonce`、`echostr`（加密过的字符串） | 参数先做 Urldecode；用 Token 重新算签名，和 `msg_signature` 比；解密 `echostr`；**1 秒内**把解密出的明文原样返回，不能加引号、不能带 BOM、不能带换行。通过后配置才生效 |
| ② 员工发消息、点按钮 | POST 请求，地址上带 `msg_signature`、`timestamp`、`nonce`；请求体里 `ToUserName`（CorpID）、`AgentID`、`Encrypt`（加密的消息体） | 校验签名；解密 `Encrypt` 得到明文 XML（消息格式见 90239，事件格式见 90240）；要被动回复就加密回复内容、生成新签名，组成响应包返回 |
| ③ 响应的时限 | | **5 秒内**没收到响应，企业微信断开连接并重新发起，共重试三次。HTTP 200 表示接收成功。处理不完就先回 200 和空串，以后用 `message/send` 主动发 |
| ④ 去重 | 重试会让同一条消息到达多次 | 有 MsgId 的消息按 MsgId 去重；事件按 `FromUserName + CreateTime` 去重 |

90930 还写明：回调不保证 100% 成功，服务失败或超时太多时企业微信可能丢弃一些回调事件，建议不要强依赖回调，另有机制对齐业务数据（内容已转述）。

### 加解密的原理

官方提供 C#、Java、Python 等语言的加解密库（「加解密库下载与返回码」），一般直接用库，不用自己写。了解原理是为了排查签名不对、解密失败：

| 环节 | 做法 |
|---|---|
| 签名 | 把 Token、timestamp、nonce、msg_encrypt 四个**值**按字典序排序，拼成一个字符串，做 SHA1，结果写成小写十六进制，和 `msg_signature` 比 |
| 加密算法 | AES-256-CBC，密钥是 32 字节的 AESKey（**不是** EncodingAESKey 本身），IV 取 AESKey 的前 16 字节，PKCS#7 填充 |
| 明文的结构 | 16 字节随机串 + 4 字节消息长度（网络字节序）+ 消息明文 + ReceiveId，加密后再 Base64 |
| 解密后检查 | 去掉前 16 字节和 4 字节长度，按长度截出消息，剩下的尾部是 ReceiveId。自建应用的回调里 ReceiveId 是企业 ID（corpid），要核对 |
| 被动回复 | 用同样的方法加密回复内容、重新算签名，返回 `Encrypt`、`MsgSignature`、`TimeStamp`、`Nonce` 四个字段 |

官方文档：[接收消息与事件 90238](https://developer.work.weixin.qq.com/document/path/90238)、[回调配置 90930](https://developer.work.weixin.qq.com/document/path/90930)、[加解密方案说明 90968](https://developer.work.weixin.qq.com/document/path/90968)、[消息格式 90239](https://developer.work.weixin.qq.com/document/path/90239)、[事件格式 90240](https://developer.work.weixin.qq.com/document/path/90240)、[被动回复消息格式 90241](https://developer.work.weixin.qq.com/document/path/90241)。90238 还提到可以用接口调试工具调试回调：「建立连接 > 接收消息」（附录 C 的 C.4 节）。

## D.2 按钮交互型、投票选择型、多项选择型卡片

### 是什么

模板卡片（`msgtype` 是 `template_card`）一共五种 `card_type`。正文第 24、25 章讲了不需要回调的两种，另外三种卡片上有按钮或选项，员工点了以后企业微信要把结果推到你的回调地址：

| card_type | 中文名 | 卡片上有什么 | 主要字段 | 客户端版本 |
|---|---|---|---|---|
| `button_interaction` | 按钮交互型 | 一排按钮，可选一个下拉框 | `button_list`（最多 6 个，`type` 0 是回调点击事件，1 是跳网址）；`button_selection` 下拉框（选项最多 10 个）；`task_id` 必填 | 3.1.6 及以上 |
| `vote_interaction` | 投票选择型 | 单选或多选题 + 提交按钮 | `checkbox`（`mode` 0 单选、1 多选，选项最多 20 个）；`submit_button`；`task_id` 必填 | 3.1.12 及以上 |
| `multiple_interaction` | 多项选择型 | 最多 3 个下拉选择器 + 提交按钮 | `select_list`（每个选项最多 10 个）；`submit_button`；`task_id` 必填 | 3.1.12 及以上 |

另外，文本通知型、图文展示型卡片填了右上角菜单 `action_menu`（1～3 个操作项）以后，也变成「支持回调的卡片」，这时 `task_id` 必填（[第 24 章](ch24-card-text-notice.md)）。

`task_id` 同一个应用里不能重复，只能由数字、字母和 `_-@` 组成，最长 128 字节。

### 用在什么场景

| 场景 | 用哪种 |
|---|---|
| 审批：同意 / 驳回，点完按钮变灰 | 按钮交互型 |
| 午餐订餐、活动报名，选一个或几个 | 投票选择型 |
| 一张卡片里选几项（日期 + 地点 + 人数） | 多项选择型 |
| 普通通知，想加一个「不再推送」菜单 | 文本通知型、图文展示型加 `action_menu` |

只要一个按钮打开网页，用文本卡片或第 24 章的文本通知型卡片就够了，不需要回调（[第 25 章](ch25-card-news-notice.md) 25.5 节有怎样选的对照）。

### 需要什么条件

| 条件 | 说明 |
|---|---|
| 应用配置了回调 | 官方写明：没有配置回调接口的应用不能发送支持回调的卡片。回调怎样配见 D.1 |
| 回调服务按协议处理事件 | 员工点击后推送 `template_card_event` 事件，带 `EventKey`（按钮的 key）、`TaskId`、`CardType`、`ResponseCode`、`SelectedItems`（投票、选择的结果）；右上角菜单是 `template_card_menu_event`（90240） |
| 回应点击 | 可以在回调的响应里被动回复「模板卡片更新消息」（90241），也可以调 D.3 的更新接口 |
| 客户端版本 | 投票选择型、多项选择型要 3.1.12 及以上；微工作台不显示模板卡片 |

发送接口和正文一样是 `message/send`，返回多一个 `response_code`（D.3）。

官方文档：[发送应用消息 90236](https://developer.work.weixin.qq.com/document/path/90236) 的「模板卡片消息」一节，[事件格式 90240](https://developer.work.weixin.qq.com/document/path/90240) 的「模板卡片事件推送」，[被动回复消息格式 90241](https://developer.work.weixin.qq.com/document/path/90241) 的「模板卡片更新消息」。

## D.3 `response_code` 和更新模板卡片接口

### 是什么

`response_code` 是一次性的「改卡片凭证」。D.2 那几种支持回调的卡片发出去以后，`message/send` 的返回里带一个 `response_code`（[第 7 章](ch07-check-result.md) 7.3 节的返回字段表里有它，正文用到的卡片不返回）。拿它调「更新模版卡片消息」接口，可以把已经发出去的卡片改掉。

![response_code 从哪里来、能用几次](images/appendix-d-02-response_code.png)

| 项目 | 内容 |
|---|---|
| 地址、方法 | `message/update_template_card?access_token=ACCESS_TOKEN`，POST |
| 主要参数 | `agentid`、`response_code` 必填；`userids`（最多 1000 个）、`partyids`、`tagids`（各最多 100 个）、`atall` 指定更新哪些人看到的卡片。注意这里是**数组**，不是 `message/send` 那种 `\|` 分隔的字符串 |
| 两种改法 | ① `button.replace_name`：把按钮改成不可点击，并换成你写的文字（例如「已同意」），只限按钮交互型、投票选择型、多项选择型；② `template_card`：整张换成一张新卡片，可以换成五种里的任何一种 |
| 哪些卡片能更新 | 只有按钮交互型、投票选择型、多项选择型，和填了 `action_menu` 的文本通知型、图文展示型 |
| 有效期和次数 | **72 小时内有效，只能用一次** |
| 两个来源 | 发送时返回一个，可以调一次；之后员工点击卡片，回调事件里也带一个 `ResponseCode`，又可以调一次 |

### 用在什么场景

| 场景 | 改法 |
|---|---|
| 审批人点了「同意」，按钮要变成「已同意」，不能再点 | `button.replace_name` |
| 审批在别的系统里处理完了，卡片要变成「已处理」的样子 | 用发送时返回的 `response_code` 整张换掉 |
| 活动取消，投票卡片要作废 | 同上 |

### 需要什么条件

| 条件 | 说明 |
|---|---|
| 发的是支持回调的卡片 | 所以前提和 D.2 一样：应用要配好回调 |
| 发送时保存 `response_code` | 和 msgid 一样，只在返回里出现一次。要存进表里（类似第 28 章 `dbo.MessageLog` 存 msgid 的做法），并记下发送时间判断 72 小时 |
| 用过就作废 | 同一个 code 调第二次会失败。返回哪个错误码 ⚠ 未核实 |

`response_code` 和撤回用的 msgid 是两回事：msgid 用来撤回整条消息（24 小时内，[第 28 章](ch28-recall.md)），`response_code` 用来改卡片的样子（72 小时内，一次）。

官方文档：[更新模版卡片消息 94888](https://developer.work.weixin.qq.com/document/path/94888)；`response_code` 的说明在 [发送应用消息 90236](https://developer.work.weixin.qq.com/document/path/90236) 的返回参数表和「模板卡片消息」特殊说明里。

## D.4 小程序通知消息

### 是什么

`msgtype` 是 `miniprogram_notice` 的消息。消息卡片上有标题、描述和几行「键：值」，员工点了打开小程序的某个页面。2019 年 6 月 28 日起，小程序通知出现在各个独立的应用里，以前是统一放在「小程序通知」会话里（90236）。

| 字段 | 必填 | 说明 |
|---|---|---|
| `appid` | 是 | 小程序的 appid，必须是和当前应用关联的小程序 |
| `page` | 否 | 点了打开的小程序页面，最长 1024 字节；不填就不跳转 |
| `title` | 是 | 标题，4～12 个汉字，支持 id 转译 |
| `description` | 否 | 描述，4～12 个汉字，支持 id 转译 |
| `emphasis_first_item` | 否 | 是否放大第一个 `content_item` |
| `content_item` | 否 | 键值对，最多 10 个；key 10 个汉字以内，value 30 个汉字以内（value 支持 id 转译） |
| `enable_id_trans`、`enable_duplicate_check`、`duplicate_check_interval` | 否 | 和正文一样（[第 26](ch26-duplicate-check.md)、[27](ch27-id-trans.md) 章） |

⚠ 90236 小程序通知的请求示例和参数表里都没有 `agentid`，其他消息类型都有。是否需要写 agentid 未核实。

### 用在什么场景

企业已经有自己的小程序（例如报销、请假小程序），通知要让员工点了直接进小程序的对应页面。没有小程序，就用第 17 章的文本卡片或第 24 章的模板卡片跳网页。

### 需要什么条件

| 条件 | 说明 |
|---|---|
| 应用关联了小程序 | 官方写明：只允许绑定了小程序的应用发送。全局错误码 48002 的帮助第 8 条也写着：非小程序的应用不能调用小程序通知消息。本书的「通知助手」没有关联小程序，发了会报错（⚠ 未实测） |
| 不支持 `@all` | 官方写明不支持 `@all` 全员发送，参数表的 touser 说明里也没有 `@all`（[第 12 章](ch12-send-to-all.md) 12.3 节提到这一点）。要发给很多人，用 toparty、totag |
| 客户端 | 微工作台（原企业号）不显示小程序通知 |
| 不能设成保密消息 | 参数表里没有 `safe`（[第 21 章](ch21-send-file.md) 21.4 节的核对表） |

官方文档：[发送应用消息 90236](https://developer.work.weixin.qq.com/document/path/90236) 的「小程序通知消息」一节。

## D.5 什么时候值得做

| 你的需求 | 建议 |
|---|---|
| 只发通知，员工看到就行 | 不用回调，正文第 15–25 章的消息类型够用 |
| 要员工确认「已读」 | 应用消息没有已读回执。可以在文本卡片里放一个确认网页的链接，员工点开时网页记一笔（网页那一端是你自己的系统，不需要配置回调） |
| 要员工在企业微信里直接点「同意 / 驳回」 | 要做 D.1 + D.2 + D.3，工作量是一个独立的网站项目，不是一个控制台程序 |
| 已经有小程序，通知要跳进小程序 | 先在后台把小程序关联到应用，再按 D.4 发 |

---

> 返回 [目录](../README.md)
