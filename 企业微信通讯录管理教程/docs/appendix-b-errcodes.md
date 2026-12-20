# 附录 B 错误码速查

这个附录把全书各章「出错了怎么办」表格里出现的错误码汇总到一处，拿到一个 errcode 时用来查它是什么意思、通常是什么原因、该怎么处理、哪几章讲过。

## B.1 怎样用这张表

- 表格按 errcode 的数字从小到大排，一共 68 个。同一个码在几章里都出现时只列一行。
- 「含义」一律按官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 转述（内容已转述）。各章的说法和官方不一致的地方，以官方为准。
- 「errmsg 开头」：只有「真实服务器」一列是 ✅ 的码，errmsg 是真实服务器的原文。其余是正文里写的，大多来自模拟接口或开发者社区，以你看到的为准；正文里没有写的用「—」。官方说明 errmsg 可能调整，程序只按 errcode 判断（第 9 章）。
- 「真实服务器」：✅ 表示至少有一章用假企业 ID、假 access_token 在真实服务器上实测过；⚠️ 表示没有一章实测过（需要真实企业才能触发），只在模拟接口上演示或按文档整理。
- 有几个码只在模拟接口里出现：模拟接口在某种情况下借用了它，真实服务器在这种情况下返回什么，正文标了「⚠ 未核实」。表里的「常见原因」写明了是哪种情况。
- 出现章节很多的 5 个码（40013、40014、41001、48002、60020），完整章节列表在 B.3。

## B.2 错误码表

| errcode | errmsg 开头 | 含义（全局错误码） | 常见原因 | 处理办法 | 出现在哪些章 | 真实服务器 |
|---|---|---|---|---|---|---|
| 40001 | invalid credential | 不合法的 secret 参数 | Secret 复制错：少了字符、多了空格、复制成了别的应用的 Secret | 回「通讯录同步」页面重新复制（第 3 章）。改配置，不要循环重试 `gettoken` | [2](ch02-three-credentials.md)、[3](ch03-contact-sync-secret.md)、[5](ch05-first-access-token.md)、[10](ch10-token-expired.md)、[13](ch13-list-member-ids.md) | ⚠️ |
| 40003 | — | 无效的 UserID | 新增成员时账号格式不对，例如以 `_` 开头、含中文 | 账号只用字母、数字和 `_-@.`，首字符是字母或数字 | [17](ch17-create-member.md)、[40](ch40-excel-upsert-members.md) | ⚠️ |
| 40004 | — | 不合法的媒体文件类型 | `media/upload` 的 type 和文件格式不对应，例如 type=image 传了 CSV | type 和格式对应，CSV 用 `file` | [42](ch42-upload-media.md) | ⚠️ |
| 40005 | — | 不合法的 type 参数 | type 写成了扩展名，或者没写 | 写 `type=file` | [42](ch42-upload-media.md) | ⚠️ |
| 40006 | — | 不合法的文件大小 | 文件不超过 5 个字节，比如空文件 | 检查文件内容 | [42](ch42-upload-media.md) | ⚠️ |
| 40007 | — | 不合法的 media_id 参数 | media_id 写错，或超过 3 天 | 重新上传（第 42 章） | [43](ch43-async-sync-users.md)、[44](ch44-replace-users.md) | ⚠️ |
| 40013 | invalid corpid | 不合法的 CorpID | 企业 ID 填错，或者和 Secret 传反了 | 到后台「我的企业」页面最下方复制企业 ID，检查参数顺序。改配置，不要重试 | 见 B.3 | ✅ |
| 40014 | invalid access_token | 不合法的 access_token | token 复制少了字符、拿 Secret 当 token、被企业微信提前作废；接口名写错但带了假 token 时也先报它 | 重新调 `gettoken`，再试一次；还是 40014 就检查 token 怎样拼进网址（第 10 章） | 见 B.3 | ✅ |
| 40031 | all list invalid（文档 90215 的示例） | 不合法的 UserID 列表：检查拼写、是否都在应用可见范围内 | `tag/deltagusers` 的账号和部门全部无效（第 38 章，依据文档 90215）；`user/batchdelete` 名单里有无效账号时，返回它还是 60111 ⚠ 未核实（第 21 章，模拟接口返回 60111）；第 22 章 `batch/invite` 三个参数都没传时模拟接口借用了它，真实返回什么 ⚠ 未核实（官方另有 81012「缺失可见范围」，可能是它） | 核对名单，逐个 `user/get` 确认 | [21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[38](ch38-remove-tag-members.md) | ⚠️ |
| 40032 | — | 不合法的 UserID 列表长度 | `user/batchdelete` 一批超过 200 个 | 用 `Chunk(200)` 分批 | [21](ch21-batch-delete-members.md) | ⚠️ |
| 40035 | — | 不合法的参数 | `tag/addtagusers`、`tag/deltagusers`：两个列表都为空、`userlist` 超过 1000、`partylist` 超过 100、写成了字符串 | 改成数组；分批 | [37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md) | ⚠️ |
| 40058 | — | 不合法的参数 | 只在模拟接口里出现：`size_type` 不在 1～4（第 23 章）、`date` 格式不对或超过 30 天（第 24 章）、`encoding_aeskey` 格式不对（第 46 章）。真实服务器返回哪个码 ⚠ 未核实 | 按各章的说明检查参数 | [23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[46](ch46-export-members.md) | ⚠️ |
| 40068 | invalid tagid（模拟接口） | 不合法的标签 ID：没有指定，或者指定的标签不存在 | tagid 写错、已经删过。漏传 tagid 时模拟接口也返回它（第 48 章）；真实服务器返回它还是 41017「缺少tagid参数」⚠ 未核实 | 用 `tag/list` 按名称重新查 tagid（第 35 章） | [32](ch32-create-tag.md)、[33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[36](ch36-get-tag-members.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[48](ch48-export-tag-members.md) | ⚠️ |
| 40070 | all list invalid（文档 90214 的示例） | 指定的标签范围节点全部无效 | `tag/addtagusers` 的账号和部门全部无效（`tag/deltagusers` 全部无效时是 40031，第 38 章） | 核对名单；检查是不是数组格式 | [37](ch37-add-tag-members.md) | ⚠️ |
| 40071 | — | 不合法的标签名字：标签名字已经存在 | 全企业已有同名标签 | 换名称，或用已有的标签 | [32](ch32-create-tag.md)、[33](ch33-update-tag.md) | ⚠️ |
| 40072 | — | 不合法的标签名字长度：不能为空，最多 32 个字 | 名称为空或超长 | 去掉首尾空格后检查长度 | [32](ch32-create-tag.md)、[33](ch33-update-tag.md) | ⚠️ |
| 40088 | — | jobid 不存在 | jobid 抄错；查导出结果时换了别的应用的 token（第 46 章模拟接口返回它，真实 ⚠ 未核实） | 用提交任务时返回的 jobid 和同一个 token | [43](ch43-async-sync-users.md)、[46](ch46-export-members.md) | ⚠️ |
| 40089 | — | 批量任务的结果已清理：只保存最近 5 次任务的结果 | 查询得太晚，中间又提交了别的任务 | 到后台通讯录看实际导入情况 | [43](ch43-async-sync-users.md) | ⚠️ |
| 40091 | — | secret 不合法，可能用了别的企业的 secret | 企业 ID 和 Secret 不是同一个企业的 | 确认两者来自同一个企业的后台 | [3](ch03-contact-sync-secret.md)、[5](ch05-first-access-token.md) | ⚠️ |
| 40092 | — | 导入文件存在不合法的内容 | CSV 不是 UTF-8、表头列名不对 | 检查编码和表头（第 43 章改坏 3） | [43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md) | ⚠️ |
| 41001 | access_token missing | 缺少 access_token 参数。access_token 要拼在网址里，不能放在请求体里 | `?access_token=` 拼错；上一步取 token 失败了没发现 | 检查拼写；取 token 后先判断 errcode | 见 B.3 | ✅ |
| 41002 | corpid missing | 缺少 corpid 参数 | 参数名拼错 | 检查 `?corpid=` | [1](ch01-how-api-works.md)、[5](ch05-first-access-token.md) | ✅ |
| 41004 | corpsecret missing | 缺少 secret 参数 | 参数名拼错（是 `corpsecret`），或 Secret 是空字符串；第 4 章故意不带参数调 `gettoken` 查 from ip | 检查拼写，确认 Secret 变量有值 | [1](ch01-how-api-works.md)、[2](ch02-three-credentials.md)、[3](ch03-contact-sync-secret.md)、[4](ch04-trusted-ip.md)、[5](ch05-first-access-token.md) | ✅ |
| 41006 | — | 缺少 media_id 参数 | 提交导入任务时请求体没写 `media_id` | 补上 `media_id` | [43](ch43-async-sync-users.md) | ⚠️ |
| 41009 | missing userid（模拟接口） | 缺少 userid 参数 | 网址里没有 `userid=`；`user/batchdelete` 的 `useridlist` 为空时模拟接口也返回它，真实返回什么 ⚠ 未核实（第 21 章） | 检查参数；名单为空时不要调用 | [14](ch14-get-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md) | ⚠️ |
| 41017 | — | 缺少 tagid 参数 | `tag/get` 不带 tagid 时返回它还是 40068，文档没写（⚠ 未核实） | 检查 `&tagid=` | [36](ch36-get-tag-members.md) | ⚠️ |
| 42001 | access_token expired | access_token 已过期，需要重新获取 | 程序运行超过 7200 秒 | 重新取 token，再试一次，只重试一次（第 10 章） | [2](ch02-three-credentials.md)、[10](ch10-token-expired.md)、[13](ch13-list-member-ids.md)、[25](ch25-list-department-ids.md)、[35](ch35-list-tags.md) | ⚠️ |
| 44001 | — | 多媒体文件为空 | multipart 里文件部分的名字不是 `media`；用了 JSON 请求体 | 按第 42 章 42.5 的写法 | [42](ch42-upload-media.md) | ⚠️ |
| 45001 | — | 多媒体文件大小超过限制。全局错误码的排查说明写的是：图片、音频不超过 5M，文件不超过 20M | 普通文件超过 20MB | 拆成几个文件。各类型的上限以 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) 文档为准：图片 10MB、语音 2MB、视频 10MB、普通文件 20MB（第 42 章 42.3）；全局错误码对图片、音频的说法不同，⚠ 未核实哪个是现在的限制 | [42](ch42-upload-media.md) | ⚠️ |
| 45009 | 真实原文 ⚠ 未核实（模拟接口写 `api freq out of limit`） | 接口调用超过限制 | 一分钟或一小时内调同一个接口太多；循环里每次都调 `gettoken`；网址里带了 `debug=1`（每分钟只有 5 次）；几个程序同时跑 | 等 60 秒重试一次；还不行就停下，查是谁在大量调用；去掉 `debug=1`（第 12 章） | [10](ch10-token-expired.md)、[12](ch12-rate-limit.md)、[22](ch22-invite-members.md)、[27](ch27-member-info-table.md) | ⚠️ |
| 45026 | — | 触发删除用户数的保护 | `batch/replaceuser` 要删除的人太多 | 检查文件是否完整；确实要删，就分几次删（第 44 章） | [44](ch44-replace-users.md) | ⚠️ |
| 45033 | — | 接口并发调用超过限制 | 同时发了太多请求 | 改成按顺序调用 | [12](ch12-rate-limit.md) | ⚠️ |
| 46004 | user no exist（模拟接口） | 指定的用户不存在 | 手机号或邮箱不在通讯录里，或这个人不在应用可见范围里；第 16 章 `email_type` 传错 | 当作「查无此人」记下来，不要反复重试：查错次数超过人数上限的 20% 会被限制 1 天 | [7](ch07-post-json.md)、[15](ch15-userid-by-mobile.md)、[16](ch16-userid-by-email.md) | ⚠️ |
| 48002 | api forbidden | API 接口无权限调用。官方说明里的第一条：写通讯录的接口只能用通讯录同步助手的 access_token 调，而且要开启通讯录同步 | 写入接口用了自建应用的 Secret；通讯录同步没开启或权限是「只读」（返回它还是 60011 ⚠ 未核实，第 3 章）；`user/list_id` 用了自建应用的 token；`media/upload` 不接受当前 Secret（第 42 章的假设，⚠ 未实测）。自建应用 token 调写入接口的情况，第 4A 章用模拟接口的区分 Secret 开关演示过 | 写入换成通讯录同步的 Secret，权限设成「API 编辑通讯录」（第 3 章）；上传报它时改用自建应用上传（第 42 章） | 见 B.3 | ⚠️ |
| 48005 | — | API 接口已废弃，建议改用新接口或新方案 | `user/get_active_stat` 已从现行文档移除，它是否返回这个码不确定 | 不要再用这个接口（附录 A A.9） | [24](ch24-active-stat.md) | ⚠️ |
| 48009 | — | API 接口无权限调用：不再允许通讯录同步助手从新增 IP 读取通讯录详情 | 用通讯录同步的 Secret、从新加的可信 IP 调读详情的接口：`user/get`、`department/get`、导出成员、导出部门。这时是不是返回 48009 ⚠ 未核实，也可能调用成功但只返回 ID（第 14 章）。第 4A、14 章用模拟接口的区分 Secret 开关演示过（errmsg 是模拟接口自拟的） | 改用自建应用的 Secret（第 4A、14、26、46 章） | [4A](ch04A-app-secret.md)、[14](ch14-get-member.md)、[26](ch26-get-department.md)、[27](ch27-member-info-table.md)、[46](ch46-export-members.md)、[47](ch47-export-departments.md) | ⚠️ |
| 60001 | — | 部门长度不符合限制。全局错误码写的是不能为空、不超过 32 个字 | 部门名称为空或太长 | 名称不要为空。长度上限两份文档不一致：创建部门文档写 1~64 个字符（第 29 章），全局错误码写 32 个字，⚠ 未核实，稳妥起见控制在 32 个字以内 | [29](ch29-create-department.md)、[30](ch30-update-department.md) | ⚠️ |
| 60003 | — | 部门 ID 不存在 | 修改、删除部门时 id 写错或已经删过；`user/update` 的 `department` 里写了不存在的部门（返回 60003 还是 60123 ⚠ 未核实，第 18 章） | 用 `department/simplelist` 核对部门 ID（第 25 章） | [8](ch08-jsonobject-body.md)、[18](ch18-update-member.md)、[30](ch30-update-department.md)、[31](ch31-delete-department.md) | ⚠️ |
| 60004 | — | 父部门不存在 | `parentid` 写错或没传 | 用 `department/simplelist` 查上级部门 ID | [29](ch29-create-department.md)、[30](ch30-update-department.md)、[40](ch40-excel-upsert-members.md) | ⚠️ |
| 60005 | — | 部门下存在成员，不允许删除 | 部门里还有人 | 先把人移走（第 31 章练习 1） | [31](ch31-delete-department.md) | ⚠️ |
| 60006 | — | 部门下存在子部门，不允许删除 | 下面还有部门 | 先删下级（第 31 章练习 2） | [31](ch31-delete-department.md) | ⚠️ |
| 60007 | — | 不允许删除根部门 | id 填了 1 | 根部门不能删 | [31](ch31-delete-department.md) | ⚠️ |
| 60008 | — | 部门已存在：部门 ID 或部门名称已存在 | 同一上级下重名；指定的 id 被占用；两个程序同时建部门 | 换名称或换 id；重新读一次部门再处理 | [29](ch29-create-department.md)、[30](ch30-update-department.md)、[40](ch40-excel-upsert-members.md) | ⚠️ |
| 60009 | — | 部门名称含有非法字符，不能含有 `: ? * " < > \|` 等字符 | 名称里有这些字符（第 29 章按创建部门文档还列了 `\`） | 去掉这些字符 | [29](ch29-create-department.md)、[30](ch30-update-department.md)、[40](ch40-excel-upsert-members.md) | ⚠️ |
| 60010 | — | 部门存在循环关系 | 新上级是自己或自己的下级 | 换一个上级（第 30 章 30.7） | [30](ch30-update-department.md) | ⚠️ |
| 60011 | — | 指定的成员/部门/标签参数无权限 | Secret 的权限范围不包括这个人或部门；部门不在自建应用的可见范围里；标签不是这个应用建的（也可能是 81011）；用只读权限调了写接口（返回它还是 48002 ⚠ 未核实，第 3 章按 48002 写）。各章的这些情况都是按官方含义推断，真实返回哪个码 ⚠ 未核实 | 检查通讯录同步的权限范围、自建应用的可见范围；标签用创建它的 Secret | [20](ch20-delete-member.md)、[26](ch26-get-department.md)、[33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[48](ch48-export-tag-members.md) | ⚠️ |
| 60020 | not allow to access from your ip（开发者社区贴出的格式） | 不安全的访问 IP | 公网 IP 不在对应 Secret 的企业可信IP里；加的是内网 IP；加到了另一个 Secret 的页面（通讯录同步和自建应用各配各的）；家庭宽带 IP 变了 | 把 errmsg 里 `from ip` 后面的 IP 加进可信IP（第 4 章） | 见 B.3 | ⚠️ |
| 60102 | userid existed | UserID 已存在 | 账号重复，检查时忽略大小写 | 改用 `user/update`；查重的字典用 `StringComparer.OrdinalIgnoreCase`（第 40 章） | [17](ch17-create-member.md)、[40](ch40-excel-upsert-members.md) | ⚠️ |
| 60103 | — | 手机号码不合法：不超过 32 位，只能有数字、加号、减号 | 新增成员时手机号格式不对；第 7 章 `user/getuserid` 缺少 `mobile`、第 15 章手机号为空或不合法时模拟接口借用了它，真实返回什么 ⚠ 未核实 | 先整理成 11 位数字（第 15 章练习 1）；第 7 章的情况对照文档检查请求体的字段名 | [7](ch07-post-json.md)、[15](ch15-userid-by-mobile.md)、[17](ch17-create-member.md) | ⚠️ |
| 60104 | mobile existed | 手机号码已存在 | 新手机号被别的成员用了 | 用 `user/getuserid` 查出是谁（第 15 章），人工核对 | [17](ch17-create-member.md)、[18](ch18-update-member.md)、[40](ch40-excel-upsert-members.md)、[43](ch43-async-sync-users.md) | ⚠️ |
| 60105 | — | 邮箱不合法 | 只在模拟接口里出现：第 16 章邮箱为空或格式不对时模拟接口借用了它，真实返回什么 ⚠ 未核实 | 查之前检查邮箱格式 | [16](ch16-userid-by-email.md) | ⚠️ |
| 60106 | email existed | 邮箱已存在 | 新邮箱被别的成员用了 | 用 `user/get_userid_by_email` 查出是谁（第 16 章） | [17](ch17-create-member.md)、[18](ch18-update-member.md)、[43](ch43-async-sync-users.md) | ⚠️ |
| 60110 | — | 用户所属部门数量超过限制：不超过 100 个 | `department` 超过 100 个 | 减少部门数 | [18](ch18-update-member.md) | ⚠️ |
| 60111 | userid not found（模拟接口） | UserID 不存在 | 账号拼错、已删除、本人已退出企业；不在自建应用的可见范围里；两次请求之间被别人删了 | 核对账号；检查可见范围（第 14 章）；批量处理时跳过并记录（第 27 章） | [6](ch06-get-json.md)、[8](ch08-jsonobject-body.md)、[9](ch09-check-errcode.md)、[14](ch14-get-member.md)、[18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[27](ch27-member-info-table.md)、[40](ch40-excel-upsert-members.md)、[41](ch41-excel-disable-missing.md) | ⚠️ |
| 60112 | — | 成员 name 参数不合法：不能为空，不超过 64 个字符 | 姓名为空或太长 | 检查 `name` | [17](ch17-create-member.md)、[43](ch43-async-sync-users.md) | ⚠️ |
| 60123 | invalid party id（模拟接口） | 无效的部门 id：部门不在通讯录里 | `department/simplelist`、`department/get` 的 id 不存在（第 25、26 章，模拟接口返回它，真实 ⚠ 未实测）；`user/update` 的 `department` 里有不存在的部门（第 18 章，返回它还是 60003 ⚠ 未核实）；导入文件的「所在部门」写成了部门名称（第 43 章，模拟接口选的，真实 ⚠ 未核实） | 先不带 id 调 `department/simplelist` 看有哪些部门；导入文件里部门写 ID | [18](ch18-update-member.md)、[25](ch25-list-department-ids.md)、[26](ch26-get-department.md)、[43](ch43-async-sync-users.md) | ⚠️ |
| 60129 | — | 成员手机和邮箱都为空 | 新增时两个都没写 | 至少写一个 | [17](ch17-create-member.md)、[43](ch43-async-sync-users.md) | ⚠️ |
| 60132 | — | is_leader_in_dept 和 department 的元素个数不一致 | 改部门时只改了 `department` | 三个数组一起改（第 18 章练习 1） | [18](ch18-update-member.md) | ⚠️ |
| 81003 | — | 标签下节点个数超过 30000 个 | 标签里的人和部门太多 | 拆成几个标签 | [37](ch37-add-tag-members.md) | ⚠️ |
| 81011 | — | 无权限操作标签 | 标签不是用这个 Secret 建的 | 用建它的 Secret；后台建的用通讯录同步的 Secret（第 33 章 33.3） | [33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md) | ⚠️ |
| 81014 | — | 标签添加成员，单次添加 user 或 party 过多 | 一次超过 1000 人或 100 个部门（返回它还是 40035 ⚠ 未核实） | 分批 | [37](ch37-add-tag-members.md) | ⚠️ |
| 301005 | — | 不允许删除创建者。要删先在管理后台转移创建者身份 | 删除、批量删除、全量覆盖时涉及企业创建人 | 从名单里去掉创建人，或先在后台转移创建者 | [20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[44](ch44-replace-users.md) | ⚠️ |
| 302003 | — | 批量导入任务的文件中 userid 有重复 | CSV 里同一个账号写了两行 | 去掉重复行（第 43 章改坏 2） | [43](ch43-async-sync-users.md)、[44](ch44-replace-users.md) | ⚠️ |
| 302004 | — | 组织架构不合法：不是一棵树、partyid 重复或为空、部门名称为空、同一上级下有同名部门 | 部门 CSV 有上述问题之一 | 逐项排查，确认根部门 1 在文件里 | [45](ch45-replace-departments.md) | ⚠️ |
| 302005 | — | 批量导入系统失败，请重新尝试导入 | 企业微信那边出错 | 重新导入 | [45](ch45-replace-departments.md) | ⚠️ |
| 302006 | — | 批量导入任务的文件中 partyid 有重复 | 部门 CSV 里同一个部门 ID 写了两行 | 去掉重复的部门 | [45](ch45-replace-departments.md) | ⚠️ |
| 302007 | — | 批量导入任务的文件中，同一个部门下有两个子部门名字一样 | 同级重名 | 改名 | [45](ch45-replace-departments.md) | ⚠️ |
| 302008 | — | 已经有一个导入任务在进行中，要等上一个任务完成 | 上一个异步任务还没完成又提交了新的 | 查到上一个任务 `status` 3 再提交 | [43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md) | ⚠️ |

正文里还提到几个不在「出错了怎么办」表格里的码，这里只列出处：-1「系统繁忙，建议稍后重试，不超过 3 次」（[第 9 章](ch09-check-errcode.md) 9.4、[第 11 章](ch11-network-timeout.md) 11.1），81013「UserID、部门ID、标签ID 全部非法或无权限」（[第 34 章](ch34-delete-tag.md) 34.2），896056「成员被禁用」（[第 19 章](ch19-disable-member.md) 19.9，以成员身份调用的接口才会遇到）。

## B.3 出现章节很多的错误码

| errcode | 出现在哪些章 |
|---|---|
| 40013 | [1](ch01-how-api-works.md)、[2](ch02-three-credentials.md)、[3](ch03-contact-sync-secret.md)、[5](ch05-first-access-token.md)、[9](ch09-check-errcode.md)、[10](ch10-token-expired.md)、[13](ch13-list-member-ids.md)、[14](ch14-get-member.md)、[15](ch15-userid-by-mobile.md)、[22](ch22-invite-members.md)、[23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[25](ch25-list-department-ids.md)、[26](ch26-get-department.md)、[36](ch36-get-tag-members.md)、[46](ch46-export-members.md) |
| 40014 | [1](ch01-how-api-works.md)、[2](ch02-three-credentials.md)、[6](ch06-get-json.md)、[7](ch07-post-json.md)、[8](ch08-jsonobject-body.md)、[9](ch09-check-errcode.md)、[10](ch10-token-expired.md)、[13](ch13-list-member-ids.md)、[14](ch14-get-member.md)、[15](ch15-userid-by-mobile.md)、[16](ch16-userid-by-email.md)、[17](ch17-create-member.md)、[18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[25](ch25-list-department-ids.md)、[26](ch26-get-department.md)、[29](ch29-create-department.md)、[30](ch30-update-department.md)、[31](ch31-delete-department.md)、[32](ch32-create-tag.md)、[33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[35](ch35-list-tags.md)、[36](ch36-get-tag-members.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[40](ch40-excel-upsert-members.md)、[41](ch41-excel-disable-missing.md)、[42](ch42-upload-media.md)、[43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md)、[46](ch46-export-members.md)、[47](ch47-export-departments.md)、[48](ch48-export-tag-members.md) |
| 41001 | [2](ch02-three-credentials.md)、[6](ch06-get-json.md)、[7](ch07-post-json.md)、[9](ch09-check-errcode.md)、[13](ch13-list-member-ids.md)、[14](ch14-get-member.md)、[15](ch15-userid-by-mobile.md)、[16](ch16-userid-by-email.md)、[17](ch17-create-member.md)、[18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[25](ch25-list-department-ids.md)、[26](ch26-get-department.md)、[29](ch29-create-department.md)、[30](ch30-update-department.md)、[31](ch31-delete-department.md)、[32](ch32-create-tag.md)、[33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[35](ch35-list-tags.md)、[36](ch36-get-tag-members.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[40](ch40-excel-upsert-members.md)、[41](ch41-excel-disable-missing.md)、[42](ch42-upload-media.md)、[43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md)、[46](ch46-export-members.md)、[47](ch47-export-departments.md)、[48](ch48-export-tag-members.md) |
| 48002 | [3](ch03-contact-sync-secret.md)、[4A](ch04A-app-secret.md)、[13](ch13-list-member-ids.md)、[17](ch17-create-member.md)、[18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[27](ch27-member-info-table.md)、[29](ch29-create-department.md)、[30](ch30-update-department.md)、[31](ch31-delete-department.md)、[32](ch32-create-tag.md)、[40](ch40-excel-upsert-members.md)、[41](ch41-excel-disable-missing.md)、[42](ch42-upload-media.md)、[43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md) |
| 60020 | [3](ch03-contact-sync-secret.md)、[4](ch04-trusted-ip.md)、[5](ch05-first-access-token.md)、[13](ch13-list-member-ids.md)、[14](ch14-get-member.md)、[15](ch15-userid-by-mobile.md)、[18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[23](ch23-join-qrcode.md)、[24](ch24-active-stat.md)、[25](ch25-list-department-ids.md)、[26](ch26-get-department.md)、[29](ch29-create-department.md)、[31](ch31-delete-department.md)、[32](ch32-create-tag.md)、[33](ch33-update-tag.md)、[34](ch34-delete-tag.md)、[35](ch35-list-tags.md)、[36](ch36-get-tag-members.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[42](ch42-upload-media.md)、[46](ch46-export-members.md) |

## B.4 先看是哪一类错误

errcode 不为 0，说明企业微信收到了请求，回答「不行」。还有两类情况根本没有 errcode：请求没到接口（HTTP 状态码不是 200），或者没收到回答（网络异常、超时）。三类的区别见第 9 章 9.2 和第 11 章 11.1：

| | errcode 不为 0 | HTTP 状态码不是 200 | 网络异常、超时 |
|---|---|---|---|
| 收到 JSON 了吗 | 收到 | 没有，正文是空的或一段 HTML | 没有收到任何回答 |
| `GetFromJsonAsync` 的表现 | 正常返回，不抛异常 | 抛 `HttpRequestException` | 抛 `HttpRequestException` 或 `TaskCanceledException` |
| 怎样处理 | `if` 判断 errcode，查本附录 B.2 | 检查网址 | try/catch，打印 `ex.Message` |

## B.5 HTTP 层面的错误和对应的 .NET 异常

下表取自第 1、5、6、9、11 章。「实测」一列写明是在哪里测的。

| 现象 | 常见原因 | .NET 里看到什么 | 处理办法 | 章节 | 实测 |
|---|---|---|---|---|---|
| HTTP 404 Not Found，正文为空 | 接口名写错（例如 `gettokn`、`user/gett`），网址里没带 token | `GetFromJsonAsync`、`GetStringAsync` 抛 `HttpRequestException: Response status code does not indicate success: 404 (Not Found).`；`GetAsync` 不抛，`StatusCode` 是 `NotFound` | 对照官方文档检查接口路径 | [1](ch01-how-api-works.md)、[9](ch09-check-errcode.md)、[11](ch11-network-timeout.md) | ✅ 真实服务器 |
| 同上，但用的是 POST | 接口名写错（例如 `user/list_idd`） | `PostAsJsonAsync` 不抛；接着 `ReadFromJsonAsync` 读空正文，抛 `System.Text.Json.JsonException: The input does not contain any JSON tokens…` | 先打印 `resp.StatusCode` 看一眼，多半是 404 | [9](ch09-check-errcode.md) | ✅ 真实服务器 |
| HTTP 200，errcode 40014 | 接口名写错，但网址里带了假 token：服务器先检查 token | 不抛异常，正常拿到 JSON | 先换对 token；还不行再查接口名 | [9](ch09-check-errcode.md) | ✅ 真实服务器 |
| HTTP 403 Forbidden，正文是一段 HTML | 网址里少了 `cgi-bin/`：`BaseAddress` 末尾没写 `/`，或相对地址开头多了 `/` | 抛 `HttpRequestException: Response status code does not indicate success: 403 (Forbidden).` | `BaseAddress` 写 `https://qyapi.weixin.qq.com/cgi-bin/`，相对地址开头不带 `/`（第 6 章 6.3） | [5](ch05-first-access-token.md)、[6](ch06-get-json.md)、[9](ch09-check-errcode.md) | ✅ 真实服务器 |
| HTTP 301 Moved Permanently | 网址写成了 `http://` | 不抛异常：`HttpClient` 自动跟随跳转到 https，程序表面正常。但第一次请求是明文发出的，Secret 已经在网络上明文走过一遍 | 地址一律写 `https://` | [1](ch01-how-api-works.md) | ✅ 真实服务器（curl） |
| 超时 | 服务器太慢；`Timeout` 设得太短，或把 `FromSeconds` 写成了 `FromMilliseconds` | 抛 `TaskCanceledException: The request was canceled due to the configured HttpClient.Timeout of N seconds elapsing.`，内层是 `TimeoutException`。默认 `Timeout` 是 100 秒 | 读取类接口等几秒重试一次；写入类接口先查结果再决定要不要重试。只 catch `HttpRequestException` 接不住超时，两个都要 catch | [11](ch11-network-timeout.md) | 模拟接口实测 |
| 连不上：端口没人听 | 主机或端口写错；公司防火墙拦截 | 抛 `HttpRequestException: Connection refused (地址:端口)`，内层 `SocketException (111)`。Windows 上的文字是 `No connection could be made because the target machine actively refused it.` | 检查网址；在浏览器打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken`，能看到一段 JSON 就说明网络通 | [1](ch01-how-api-works.md)、[11](ch11-network-timeout.md) | 沙箱实测（Linux 原文）；⚠️ Windows 原文未实机验证 |
| 连不上：找不到主机 | 域名写错；电脑上不了网、DNS 不通 | 抛 `HttpRequestException: Name or service not known (域名:443)`。Windows 上的文字是 `No such host is known.` | 检查域名 `qyapi.weixin.qq.com` 的拼写 | [1](ch01-how-api-works.md)、[11](ch11-network-timeout.md) | 沙箱实测（Linux 原文）；⚠️ Windows 原文未实机验证 |
| 下载文件失败 | 二维码图片、导出文件的链接不是接口调用；导出文件的链接超过 2 小时失效 | `GetByteArrayAsync` 抛 `HttpRequestException`，没有 errcode | 导出文件过期就重新提交导出任务 | 第 [23](ch23-join-qrcode.md)、[46](ch46-export-members.md) 章 | ⚠️ 未实测 |

调试这些错误的具体做法（看原始 JSON、看自己发了什么、断点）见 [附录 C](appendix-c-debugging.md)。

返回 [README](../README.md)
