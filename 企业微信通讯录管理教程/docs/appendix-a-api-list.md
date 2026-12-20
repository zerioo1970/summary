# 附录 A 接口速查表

这个附录把全书用到的 34 个接口列在一起，写程序时用来查地址、方法、用哪个 Secret 和在哪一章讲过。

## A.1 怎样用这张表

- 「接口路径」都省略了前缀 `https://qyapi.weixin.qq.com/cgi-bin/`。完整地址是前缀加路径，再加 `?access_token=ACCESS_TOKEN`（`gettoken` 除外）。程序里把前缀写在 `BaseAddress` 里，相对地址开头不带 `/`（第 6 章）。
- 「方法」是 GET 时，参数全在网址里；是 POST 时，`access_token` 在网址里，其他参数是 JSON 请求体（第 7 章）。`media/upload` 例外，请求体是 multipart（第 42 章）。
- 「用哪个 Secret」只有两个值：**通讯录同步**、**自建应用**。规则在 A.2，依据是官方 [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 和各章的结论（内容已转述）。用错 Secret 时看到的错误码见 [附录 B](appendix-b-errcodes.md)。
- 「关键参数」只列本书用到的，不含 `access_token`。完整参数以各章的「接口的原始格式」和官方文档为准。
- 「章节」里第一个链接是详细讲这个接口的那一章，后面是另外用到它的章节。
- 所有接口都要先把电脑的公网 IP 加进**对应 Secret** 的企业可信IP：通讯录同步在「通讯录同步」页面配，自建应用在应用详情页配（[第 4 章](ch04-trusted-ip.md)、[第 4A 章](ch04A-app-secret.md) 4A.5）。

## A.2 两个 Secret 各能做什么

| | 通讯录同步 Secret | 自建应用 Secret |
|---|---|---|
| 在后台哪里 | 「管理工具」→「通讯录同步」（第 3 章） | 「应用管理」→「应用」→ 点进自建应用（[第 4A 章](ch04A-app-secret.md)） |
| 范围 | 全公司 | 应用的可见范围。要读全公司，可见范围设成根部门 |
| 写通讯录（增删改成员、部门、标签，异步导入） | **能**，权限要设成「API 编辑通讯录」 | 不能（「通讯录管理概述」写明自建应用只能读通讯录；标签见下面「标签」一行） |
| 读 ID：`user/list_id`、`department/simplelist` | 能。`user/list_id` **只能**用它 | `simplelist` 能，只返回可见范围里的部门；`user/list_id` 不能 |
| 读详情：读取成员、获取部门成员、获取部门成员详情、获取部门列表、获取单个部门详情、导出成员、导出成员详情、导出部门 | 2022 年 8 月 15 日以后**新加的可信 IP** 上停用（过去 90 天用过的 IP 暂时不受影响）。全局错误码 48009 说的就是这种情况（⚠ 未实测） | 能，只返回可见范围里的数据 |
| 不在停用名单里的读接口：`user/getuserid`、`user/get_userid_by_email`、`tag/list`、`tag/get`、`export/taguser`、`batch/getresult` | 能调。`tag/get` 返回的 `name` 会不会有，⚠ 未核实（第 36 章 36.2） | 能，只返回可见范围里的人 |
| 敏感字段（手机、邮箱、性别、头像、地址、个人二维码） | 新 IP 上读详情的接口都停用了 | 2022 年 6 月 20 日以后创建的应用读不到（第 14 章 14.2） |
| 标签 | 能管理自己建的和后台（超级管理组）建的标签（全局错误码 81011 的说明） | 能不能用 `tag/create` 建标签 ⚠ 未核实：「创建标签」和「通讯录管理概述」两处说法对不上（第 32 章）；就算能建，也只能管理自己建的标签 |
| 本书怎样用 | 取 ID、所有写入、标签管理、异步导入 | 读成员详情、部门详情、标签成员姓名、异步导出 |

依据：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)、[通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193)、[基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，以及第 2、3、4A、14、25、32、36 章（内容已转述）。怎样新建自建应用、取得 Secret，以及一个程序里同时用两个 token 的写法，见 [第 4A 章](ch04A-app-secret.md)。⚠ 两个 Secret 在真实企业里的实际表现都没有实机验证，表中是按文档整理的。

一句话记住：**通讯录同步负责取 ID 和写，自建应用负责读详情。** 标签的管理和增删成员统一用通讯录同步；只有要读成员姓名的 `tag/get`（第 36 章）和 `export/taguser`（第 48 章）用自建应用。

## A.3 基础

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `gettoken` | GET | 用企业 ID 和 Secret 换 access_token，有效期 7200 秒 | 两个都行。用哪个 Secret 换，token 就有哪个的权限 | `corpid`、`corpsecret`（参数名不是 `secret`） | [第 5 章](ch05-first-access-token.md)；格式见 [第 1 章](ch01-how-api-works.md)，凭证见 [第 2 章](ch02-three-credentials.md)，验证 Secret 见 [第 3 章](ch03-contact-sync-secret.md)，查公网 IP 见 [第 4 章](ch04-trusted-ip.md)，过期见 [第 10 章](ch10-token-expired.md)；第 13 章以后每个程序开头都调一次 |

第 6–12 章没有新接口，用 `user/get`、`user/getuserid`、`user/update`、`user/list_id` 做演示，它们列在 A.4。

## A.4 成员

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `user/list_id` | POST | 一次取回全部「账号-部门」记录 | 通讯录同步（只能用它） | `limit`（本书固定 10000）、`cursor`（不用）。返回 `next_cursor` 不为空表示还有数据 | [第 13 章](ch13-list-member-ids.md)；[第 12](ch12-rate-limit.md)、[14](ch14-get-member.md)、[17](ch17-create-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[27](ch27-member-info-table.md)、[28](ch28-department-tree.md)、[31](ch31-delete-department.md)、[34](ch34-delete-tag.md)、[36](ch36-get-tag-members.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md)、[40](ch40-excel-upsert-members.md)、[41](ch41-excel-disable-missing.md)、[43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md) 章 |
| `user/get` | GET | 按账号读一个人的详细信息 | 自建应用 | `userid`（不区分大小写） | [第 14 章](ch14-get-member.md)；演示见 [第 6](ch06-get-json.md)、[8](ch08-jsonobject-body.md)、[9](ch09-check-errcode.md)、[10](ch10-token-expired.md)、[11](ch11-network-timeout.md)、[12](ch12-rate-limit.md) 章；[第 18](ch18-update-member.md)、[19](ch19-disable-member.md)、[20](ch20-delete-member.md)、[21](ch21-batch-delete-members.md)、[22](ch22-invite-members.md)、[27](ch27-member-info-table.md)、[36](ch36-get-tag-members.md)、[41](ch41-excel-disable-missing.md)、[43](ch43-async-sync-users.md)、[44](ch44-replace-users.md) 章 |
| `user/getuserid` | POST | 用手机号查账号 | 通讯录同步（⚠ 新 IP 上未实机验证） | `mobile`（5~32 字节）。查错次数超过人数上限的 20%，1 天内不能调用 | [第 15 章](ch15-userid-by-mobile.md)；演示见 [第 7 章](ch07-post-json.md) |
| `user/get_userid_by_email` | POST | 用邮箱查账号 | 通讯录同步（⚠ 新 IP 上未实机验证） | `email`、`email_type`（数字，1 企业邮箱，默认；2 个人邮箱） | [第 16 章](ch16-userid-by-email.md) |
| `user/create` | POST | 新增成员，成功时 errmsg 是 `created` | 通讯录同步（编辑权限） | `userid`、`name` 必填；`mobile` 和 `email` 至少一个；`department`、`order`、`is_leader_in_dept` 个数一致；`to_invite` | [第 17 章](ch17-create-member.md)；[第 40 章](ch40-excel-upsert-members.md) |
| `user/update` | POST | 修改成员，不传的字段不变，`department` 整体替换；成功时 errmsg 是 `updated` | 通讯录同步 | `userid` 必填（只用来找人），其余字段可选 | [第 18 章](ch18-update-member.md)；演示见 [第 8 章](ch08-jsonobject-body.md)；[第 31](ch31-delete-department.md)、[40](ch40-excel-upsert-members.md) 章 |
| `user/update`（`enable`） | POST | 禁用、启用成员 | 通讯录同步 | `userid`、`enable`（数字，1 启用，0 禁用） | [第 19 章](ch19-disable-member.md)；[第 41 章](ch41-excel-disable-missing.md) |
| `user/delete` | GET | 删除一个成员，不能恢复 | 通讯录同步 | `userid` | [第 20 章](ch20-delete-member.md) |
| `user/batchdelete` | POST | 批量删除成员；名单里有一个无效账号整批失败 | 通讯录同步 | `useridlist`，最多 200 个 | [第 21 章](ch21-batch-delete-members.md) |
| `batch/invite` | POST | 邀请成员激活企业微信；errcode 0 时还要看 `invaliduser` 等数组 | 通讯录同步（自建应用能不能调 ⚠ 未核实） | `user` ≤1000、`party` ≤100、`tag` ≤100，不能三个都不传 | [第 22 章](ch22-invite-members.md) |
| `corp/get_join_qrcode` | GET | 取加入企业二维码的图片网址，链接有效期 7 天 | 通讯录同步（文档写明） | `size_type`，1～4 | [第 23 章](ch23-join-qrcode.md) |
| `user/get_active_stat` | POST | 查某一天的活跃成员数。**已从现行官方文档移除**，见 A.9 | 通讯录同步（按 2022 年存档） | `date`，`yyyy-MM-dd`，最多 30 天前 | [第 24 章](ch24-active-stat.md) |

`user/update` 占两行，因为第 18、19 章分别讲它的两种用法，接口本身是同一个，计数时只算一个。

## A.5 部门

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `department/simplelist` | GET | 取部门 ID 列表，每项是 `id`、`parentid`、`order` | 通讯录同步（全部部门）；自建应用只返回可见范围里的 | `id` 可选。不填返回全部；填了返回这个部门和它下面所有层级 | [第 25 章](ch25-list-department-ids.md)；[第 2](ch02-three-credentials.md)、[26](ch26-get-department.md)、[27](ch27-member-info-table.md)、[28](ch28-department-tree.md)、[29](ch29-create-department.md)、[30](ch30-update-department.md)、[31](ch31-delete-department.md)、[40](ch40-excel-upsert-members.md)、[45](ch45-replace-departments.md) 章 |
| `department/get` | GET | 读一个部门的名称、负责人等，字段包在 `department` 对象里 | 自建应用 | `id`（必填） | [第 26 章](ch26-get-department.md)；[第 27](ch27-member-info-table.md)、[28](ch28-department-tree.md)、[30](ch30-update-department.md)、[40](ch40-excel-upsert-members.md)、[45](ch45-replace-departments.md) 章 |
| `department/create` | POST | 新增部门，成功时 errmsg 是 `created`，返回新部门 `id` | 通讯录同步（编辑权限） | `name`、`parentid` 必填；`order`；`id`（指定时必须大于 1） | [第 29 章](ch29-create-department.md)；[第 40 章](ch40-excel-upsert-members.md) |
| `department/update` | POST | 改名、移动到别的上级、改排序 | 通讯录同步 | `id` 必填；`name`、`parentid`、`order` 可选 | [第 30 章](ch30-update-department.md) |
| `department/delete` | GET | 删除部门。部门下还有成员或子部门时删不掉，根部门不能删 | 通讯录同步 | `id` | [第 31 章](ch31-delete-department.md) |

## A.6 标签

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `tag/create` | POST | 新建标签，返回 `tagid`；标签归创建它的应用管 | 通讯录同步 | `tagname`（32 个字以内，全企业不重名）、`tagid` 可选 | [第 32 章](ch32-create-tag.md) |
| `tag/update` | POST | 改标签名称 | 通讯录同步（必须是标签的创建者，后台建的也行） | `tagid`、`tagname` | [第 33 章](ch33-update-tag.md) |
| `tag/delete` | GET | 删除标签，成员和部门本身不受影响 | 通讯录同步（同上） | `tagid` | [第 34 章](ch34-delete-tag.md) |
| `tag/list` | GET | 列出全部标签的 `tagid` 和 `tagname` | 通讯录同步（自建应用也能取到全部） | 无 | [第 35 章](ch35-list-tags.md)；第 32–34、36、38 章用来核对 |
| `tag/get` | GET | 读一个标签里的成员（`userlist`）和部门（`partylist`） | 要姓名用自建应用（第 36 章）；只核对账号可以用通讯录同步（第 37、38 章） | `tagid` | [第 36 章](ch36-get-tag-members.md)；[第 34](ch34-delete-tag.md)、[37](ch37-add-tag-members.md)、[38](ch38-remove-tag-members.md) 章 |
| `tag/addtagusers` | POST | 给成员、部门加标签；全部无效时 40070，部分无效时 errcode 0 加 `invalidlist` | 通讯录同步 | `tagid`；`userlist` ≤1000、`partylist` ≤100，不能同时为空 | [第 37 章](ch37-add-tag-members.md) |
| `tag/deltagusers` | POST | 去掉标签里的成员、部门；全部无效时 40031；成功时 errmsg 是 `deleted` | 通讯录同步 | 同 `tag/addtagusers` | [第 38 章](ch38-remove-tag-members.md) |

## A.7 批量导入

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `media/upload` | POST | 上传临时素材，得到 3 天内有效的 `media_id`；成功时 errmsg 可能是空字符串 | 通讯录同步（⚠ 未实机验证；报 48002 时改用自建应用上传，`media_id` 照样能交给导入接口） | 网址里 `type=file`；multipart 里文件部分的名字是 `media`；文件大于 5 字节，普通文件不超过 20MB | [第 42 章](ch42-upload-media.md)；[第 43](ch43-async-sync-users.md)、[44](ch44-replace-users.md)、[45](ch45-replace-departments.md) 章 |
| `batch/syncuser` | POST | 异步增量更新成员：文件里的新增或更新，文件外的不动 | 通讯录同步（编辑权限） | `media_id`、`to_invite`、`callback`（不用） | [第 43 章](ch43-async-sync-users.md)；[第 45 章](ch45-replace-departments.md) |
| `batch/replaceuser` | POST | 异步全量覆盖成员：文件里没有的人被**删除**，有删除保护（45026） | 通讯录同步（编辑权限） | 同 `batch/syncuser` | [第 44 章](ch44-replace-users.md) |
| `batch/replaceparty` | POST | 异步全量覆盖部门：文件里没有的部门删除，部门下还有人时暂缓 | 通讯录同步（编辑权限） | `media_id`、`callback`（不用） | [第 45 章](ch45-replace-departments.md) |
| `batch/getresult` | GET | 查异步导入任务的进度和每行结果；`status` 3 是完成 | 通讯录同步（和提交任务用同一个 token） | `jobid` | [第 43 章](ch43-async-sync-users.md)；[第 44](ch44-replace-users.md)、[45](ch45-replace-departments.md) 章 |

## A.8 导出

| 接口路径 | 方法 | 用途 | 用哪个 Secret | 关键参数 | 章节 |
|---|---|---|---|---|---|
| `export/simple_user` | POST | 提交「导出成员」任务（账号、姓名、部门），返回 `jobid` | 自建应用（通讯录同步在新 IP 上停用） | `encoding_aeskey`（43 个字母数字）、`block_size`（可选，10⁴～10⁶） | [第 46 章](ch46-export-members.md)；[第 47](ch47-export-departments.md)、[48](ch48-export-tag-members.md) 章对照 |
| `export/user` | POST | 提交「导出成员详情」任务 | 自建应用（同上） | 同 `export/simple_user` | [第 46 章](ch46-export-members.md) |
| `export/department` | POST | 提交「导出部门」任务，文件里是 `department` 数组 | 自建应用（同上） | `encoding_aeskey`、`block_size`（每个文件的部门数） | [第 47 章](ch47-export-departments.md) |
| `export/taguser` | POST | 提交「导出标签成员」任务，文件里是 `tagname`、`userlist`、`partylist` | 自建应用（和第 36 章一致；不在停用名单里） | `tagid`、`encoding_aeskey`、`block_size`（人数加部门数） | [第 48 章](ch48-export-tag-members.md) |
| `export/get_result` | GET | 查导出结果；`status` 2 是完成，`data_list[].url` 2 小时内有效 | 和提交任务**同一个应用**的 token | `jobid` | [第 46 章](ch46-export-members.md)；[第 47](ch47-export-departments.md)、[48](ch48-export-tag-members.md) 章 |

`data_list[].url` 指向的加密文件、`corp/get_join_qrcode` 返回的二维码图片，下载时都**不带** access_token，不是企业微信的接口调用，出错时不返回 errcode，只会抛 `HttpRequestException`（第 23、46 章）。

## A.9 第 24 章的 user/get_active_stat 已从现行官方文档移除

第 24 章开头写明：`user/get_active_stat`（获取企业活跃成员数）在现在的官方文档目录里已经找不到，文档编号 92714 的页面打开是空白（2026 年 12 月核对）。第 24 章的接口格式依据的是 [2022 年 5 月的网页存档](http://web.archive.org/web/20220526181947/https://developer.work.weixin.qq.com/document/path/92714)。编写本附录时又核对了一次：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 页面左侧的「通讯录管理 → 成员管理」目录里同样没有这一篇。

| 问题 | 情况 |
|---|---|
| 真实服务器还能不能调 | ⚠ 未实机验证。用假 access_token 测不出来，因为服务器先检查 token（第 24 章 24.3） |
| 下线了会报什么 | 全局错误码里有 48005「API 接口已废弃」，这个接口是否返回它 ⚠ 不确定 |
| 怎样处理 | 在真实企业里调一次。返回 48005 之类的错误就不要再用；需要活跃情况时到管理后台看 |

## A.10 正文提到但没有使用的接口

| 接口 | 为什么不用 | 在哪一章说明 |
|---|---|---|
| `user/list`（获取部门成员详情） | 在通讯录同步对新 IP 停用的名单里；取账号改用 `user/list_id`，读详情用 `user/get` | [第 13 章](ch13-list-member-ids.md) 13.2 |
| `department/list`（获取部门列表） | 官方说性能较低，而且在停用名单里；改用 `department/simplelist` + `department/get` | [第 25 章](ch25-list-department-ids.md) 25.2 |

返回 [README](../README.md)
