# 企业微信通讯录管理教程（C#）

用 C# 调用企业微信服务端 API，读取和管理企业通讯录：成员、部门、标签、批量导入和导出。

> **版本基线**
>
> - .NET 10 SDK + C# 14 + Visual Studio 2026，示例都是控制台程序
> - HTTP 和 JSON 只用 .NET 自带的 `HttpClient`、`System.Net.Http.Json`、`System.Text.Json.Nodes`，不用第三方企业微信 SDK
> - 读 Excel 用 ClosedXML 0.105.1（第 39、40 章）
> - 企业微信服务端 API：接口格式以 [企业微信开发者中心](https://developer.work.weixin.qq.com/) 官方文档为准，写每章时逐个核对

## 这本教程写给谁

- 会 C#，做过 ASP.NET WebForm 和 SQL Server 开发，不需要再讲变量、循环、类；
- 没调过企业微信的接口，或者调过但不清楚 access_token、权限、错误码是怎么回事；
- 想用程序代替手工在管理后台一个个加人、改人、删人。

## 每章怎么写

- **一章只讲一个功能点**，章数多，每章短。
- 每章按同样的顺序展开：这个功能是什么、用在什么场景、什么时候不该用 → 原理图 → 接口原始格式（地址、方法、参数表、返回字段表）→ 最简 C# 代码 → 运行结果 → 改坏一处试试 → 出错了怎么办（错误码表）→ 踩坑警告 → 练习和参考答案。
- 代码保持最简：每章都是一个完整的控制台程序，复制就能运行；请求体用匿名对象，返回值用 `JsonNode` 按字段名取，不为 JSON 定义类，不做 token 缓存之类的封装。
- 按 2000 人以内的企业编写：能一次取完的接口不讲分页，只检查返回里是否提示「还有数据」。
- 每个程序开头都有几行取 access_token 的代码。这几行在每章重复出现，是为了让每章都能单独运行。

## 怎样验证的

- 代码逻辑（成功返回、批量处理）用一个按官方文档格式返回数据的**模拟接口**实测，脚本在 `tools/mock_wecom.py`、`tools/run.sh`。
- 真实服务器的报错用**假企业 ID、假 access_token** 实测，正文标「✅ 真实服务器」。
- 需要真实企业才能看到的成功输出、后台界面操作，标「⚠️ 未实机验证」。

## 先看这里：两个 Secret

企业微信官方文档《通讯录同步接口调整》（[96079](https://developer.work.weixin.qq.com/document/path/96079)）规定：2022 年 8 月以后，用「通讯录同步」的 Secret 从新的 IP 调用时，只能读 ID（成员账号、部门 ID），不能读姓名、部门名称、手机号等详情；新增、修改、删除这些写入接口不受影响。所以本书用两个 Secret：

| Secret | 本书用它做什么 |
|---|---|
| 通讯录同步的 Secret | 读成员账号和部门 ID；新增、修改、禁用、删除成员和部门；管理标签；异步导入 |
| 自建应用的 Secret | 读成员详情、部门名称、标签成员姓名；导出成员、部门、标签成员 |

第 2 章讲两种 Secret 的区别，第 3 章讲怎样取得通讯录同步的 Secret（3.4 节有每章用哪个 Secret 的对照表），第 4A 章讲怎样创建自建应用并取得它的 Secret。另外，2022 年 6 月 20 日以后新建的自建应用读不到成员的手机号等敏感字段（第 14、27 章说明了怎样处理）。

第 24 章的「查询活跃成员数」接口已经从现行官方文档里移除，该章开头有说明。

## 学习路径

| 路径 | 章节 | 用时 | 学完能做什么 |
|---|---|---|---|
| 最短路径 | 第 1–20 章 | 约 15 小时 | 读取全部成员，新增、修改、禁用、删除成员 |
| 完整路径 | 第 1–48 章 + 附录 | 约 37 小时，每天 2 小时约 4 周 | 成员、部门、标签的全部操作，Excel 导入，异步批量导入和导出 |

## 进度

第 1–48 章、第 4A 章和附录 A–C 全部写完（✅）。

## 目录

### 第一部分 原理和准备

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 1 | [企业微信 API 是怎么工作的](docs/ch01-how-api-works.md) | 程序发请求、企业微信服务器返回 JSON，一问一答的全过程 | ✅ |
| 2 | [三个凭证：corpid、Secret、access_token](docs/ch02-three-credentials.md) | 三个凭证各是什么、谁发给谁、为什么不直接用 Secret 调接口 | ✅ |
| 3 | [后台准备一：开启通讯录同步并取得 Secret](docs/ch03-contact-sync-secret.md) | 后台菜单路径；「API 编辑通讯录」和只读权限的区别 | ✅ |
| 4 | [后台准备二：配置企业可信IP](docs/ch04-trusted-ip.md) | 为什么要配；怎样查电脑的公网 IP；不配时的 60020 报错 | ✅ |
| 4A | [后台准备三：创建自建应用并取得 Secret](docs/ch04A-app-secret.md) | 新建应用、AgentId 和 Secret、可见范围、应用自己的可信 IP；一个程序同时用两个 token；用错 Secret 时的 48009、48002 | ✅ |
| 5 | [第一次调用：取得 access_token](docs/ch05-first-access-token.md) | 在 VS 2026 建控制台项目，调 `gettoken` | ✅ |
| 6 | [C# 发 GET 请求并读取 JSON](docs/ch06-get-json.md) | `GetFromJsonAsync` + `JsonNode` 按字段名取值 | ✅ |
| 7 | [C# 发 POST 请求](docs/ch07-post-json.md) | `PostAsJsonAsync` + 匿名对象，以及扩展方法是什么 | ✅ |
| 8 | [按条件组装请求体](docs/ch08-jsonobject-body.md) | 用 `JsonObject` 实现「有值才传这个字段」 | ✅ |
| 9 | [判断接口有没有出错](docs/ch09-check-errcode.md) | HTTP 是 200 也可能出错；errcode 和 errmsg；怎样查错误码 | ✅ |
| 10 | [access_token 过期了怎么办](docs/ch10-token-expired.md) | 7200 秒有效期；42001、40014 报错；过期后重新获取 | ✅ |
| 11 | [网络异常和超时](docs/ch11-network-timeout.md) | `HttpRequestException`、超时设置、用 try/catch 捕获 | ✅ |
| 12 | [调用频率限制](docs/ch12-rate-limit.md) | 频率超限的报错；批量调用时加等待 | ✅ |

### 第二部分 成员

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 13 | [读取全部成员的账号](docs/ch13-list-member-ids.md) | `user/list_id`：一次取回全部账号、去重 | ✅ |
| 14 | [读取一个成员的详细信息](docs/ch14-get-member.md) | `user/get`：字段说明；敏感字段为什么可能读不到 | ✅ |
| 15 | [用手机号查账号](docs/ch15-userid-by-mobile.md) | `user/getuserid` | ✅ |
| 16 | [用邮箱查账号](docs/ch16-userid-by-email.md) | `user/get_userid_by_email` | ✅ |
| 17 | [新增成员](docs/ch17-create-member.md) | `user/create`：必填字段；账号或手机号重复 | ✅ |
| 18 | [修改成员](docs/ch18-update-member.md) | `user/update`：不传的字段不变；部门会被整体替换 | ✅ |
| 19 | [禁用和启用成员](docs/ch19-disable-member.md) | `user/update` 的 `enable` 字段；禁用和删除的区别 | ✅ |
| 20 | [删除一个成员](docs/ch20-delete-member.md) | `user/delete`；删除前先确认 | ✅ |
| 21 | [批量删除成员](docs/ch21-batch-delete-members.md) | `user/batchdelete`：最多 200 个；有一个无效账号整批失败 | ✅ |
| 22 | [邀请成员激活企业微信](docs/ch22-invite-members.md) | `batch/invite` | ✅ |
| 23 | [获取加入企业二维码](docs/ch23-join-qrcode.md) | `corp/get_join_qrcode` | ✅ |
| 24 | [查询活跃成员数](docs/ch24-active-stat.md) | `user/get_active_stat` | ✅ |

### 第三部分 部门

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 25 | [读取全部部门 ID](docs/ch25-list-department-ids.md) | `department/simplelist`：id、parentid、order | ✅ |
| 26 | [读取一个部门的详细信息](docs/ch26-get-department.md) | `department/get`：部门名称、负责人 | ✅ |
| 27 | [组合：取出全部员工的账号、姓名、部门名称、手机号](docs/ch27-member-info-table.md) | 把第 13、14、25、26 章串起来：先建「部门 ID → 名称」字典，再逐个读成员详情；读某人失败时跳过并记录 | ✅ |
| 28 | [输出组织架构树](docs/ch28-department-tree.md) | 用 parentid 把部门排成树形 | ✅ |
| 29 | [新增部门](docs/ch29-create-department.md) | `department/create` | ✅ |
| 30 | [修改部门](docs/ch30-update-department.md) | `department/update`：改名、移动到别的上级部门 | ✅ |
| 31 | [删除部门](docs/ch31-delete-department.md) | `department/delete`：部门下还有成员或子部门时删不掉 | ✅ |

### 第四部分 标签

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 32 | [标签是什么，新建一个标签](docs/ch32-create-tag.md) | 标签和部门的区别；`tag/create` | ✅ |
| 33 | [修改标签名称](docs/ch33-update-tag.md) | `tag/update` | ✅ |
| 34 | [删除标签](docs/ch34-delete-tag.md) | `tag/delete` | ✅ |
| 35 | [列出全部标签](docs/ch35-list-tags.md) | `tag/list` | ✅ |
| 36 | [查看标签里有哪些人](docs/ch36-get-tag-members.md) | `tag/get` | ✅ |
| 37 | [给成员加标签](docs/ch37-add-tag-members.md) | `tag/addtagusers`；部分成员失败时的 invalidlist | ✅ |
| 38 | [给成员去掉标签](docs/ch38-remove-tag-members.md) | `tag/deltagusers` | ✅ |

### 第五部分 批量处理

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 39 | [用 C# 读取 Excel](docs/ch39-read-excel.md) | ClosedXML：打开文件、按行按列取值、数字格式单元格 | ✅ |
| 40 | [用 Excel 新增或更新成员](docs/ch40-excel-upsert-members.md) | 表格列：员工ID、姓名、手机号、部门名称。部门名称写成从一级部门开始的完整路径（如「华东区/销售部」），解决重名；路径里不存在的部门自动新建；账号存在就修改，不存在就新增；表格里没有的人不动 | ✅ |
| 41 | [以表格为准：表格里没有的人自动禁用](docs/ch41-excel-disable-missing.md) | 在第 40 章基础上，找出企业微信里有、表格里没有的人，先列出名单确认，再用 `enable = 0` 禁用；讲清禁用后的状态和怎样重新启用 | ✅ |
| 42 | [上传文件到企业微信](docs/ch42-upload-media.md) | `media/upload`：取得 media_id | ✅ |
| 43 | [异步增量导入成员](docs/ch43-async-sync-users.md) | 生成 CSV → `batch/syncuser` 提交任务 → `batch/getresult` 查询进度和每行结果 | ✅ |
| 44 | [全量覆盖成员](docs/ch44-replace-users.md) | `batch/replaceuser`：文件里没有的人会被删除，怎样防止误删 | ✅ |
| 45 | [全量覆盖部门](docs/ch45-replace-departments.md) | `batch/replaceparty` | ✅ |
| 46 | [导出全部成员](docs/ch46-export-members.md) | `export/simple_user`、`export/user` → `export/get_result` → 下载 → 解密；完整讲清导出流程 | ✅ |
| 47 | [导出全部部门](docs/ch47-export-departments.md) | `export/department`；沿用第 46 章的流程，只讲不同的地方，以及什么时候逐个读就够了 | ✅ |
| 48 | [导出标签成员](docs/ch48-export-tag-members.md) | `export/taguser`；沿用第 46 章的流程，只讲不同的地方 | ✅ |

### 附录

| 附录 | 内容 | 状态 |
|---|---|---|
| A | [接口速查表](docs/appendix-a-api-list.md)：全部接口的地址、方法、用途、所在章节 | ✅ |
| B | [错误码速查](docs/appendix-b-errcodes.md)：错误码、含义、处理办法 | ✅ |
| C | [调试方法](docs/appendix-c-debugging.md)：官方接口调试工具、错误码查询页、怎样看原始 JSON | ✅ |

各章用到的接口都已核对官方文档（2026-12）。

## 文件组织

```
企业微信通讯录管理教程/
├── README.md              # 本文件
├── docs/
│   ├── chNN-<英文slug>.md  # 每章一个文件
│   └── images/            # 配图
├── code/
│   └── chNN/              # 每章的完整项目：StepN-…（正文步骤）、AnswerN-…（练习答案）
└── tools/                 # 模拟接口、运行脚本、配图源文件、正文渲染脚本
```
