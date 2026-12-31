# 附录 B 本书没讲的通讯录功能

正文讲的是逐个读写成员、部门、标签，以及用 CSV 同步通讯录（第 17、18 章）。下面四类功能也常用，这里只说它们是什么、什么时候用、用哪个 Secret、要注意什么，不展开代码。接口细节以官方文档为准。

## B.1 异步批量导入：一次导入几千人

**是什么**：把成员或部门写成一个 CSV 文件，先上传给企业微信，再让它在后台慢慢处理。提交后马上返回一个任务 ID（jobid），过一会儿用 jobid 查进度和每一行的结果。

| 接口 | 做什么 | 官方文档 |
|---|---|---|
| `batch/syncuser` | 增量更新成员：文件里有的人新增或修改，没有的人不动 | [增量更新成员](https://developer.work.weixin.qq.com/document/path/90980) |
| `batch/replaceuser` | 全量覆盖成员：**文件里没有的人会被删除** | [全量覆盖成员](https://developer.work.weixin.qq.com/document/path/90981) |
| `batch/replaceparty` | 全量覆盖部门：**文件里没有、并且下面没有成员和子部门的部门会被删除**；还有成员或子部门的暂时不删，下次导入成员把人移走后自动删除 | [全量覆盖部门](https://developer.work.weixin.qq.com/document/path/90982) |
| `batch/getresult` | 用 jobid 查任务进度和结果 | [获取异步任务结果](https://developer.work.weixin.qq.com/document/path/90983) |

```mermaid
graph TB
    A["按官方模板<br/>准备 CSV 文件"] --> B["上传文件<br/>得到 media_id"]
    B --> C["batch/syncuser<br/>提交，得到 jobid"]
    C --> D["batch/getresult<br/>查进度，直到完成"]
```

| 要点 | 说明 |
|---|---|
| 用哪个 Secret | 通讯录同步（官方权限说明：须拥有通讯录的写权限） |
| 什么时候用 | 一次要处理几万人；几千人以内用第 17、18 章逐个调接口的做法，能先预览计划、看清每个人的结果 |
| 最大的风险 | `replaceuser` 会删掉文件里没有的人。正式企业里用之前先导出备份，先在测试企业试 |
| 文件格式 | CSV 列名和顺序有官方模板，详见各接口文档 |

## B.2 异步导出：一次导出全部成员

**是什么**：让企业微信把成员、部门或标签成员整理成文件，返回下载地址。和第 10 章逐个 `user/get` 相比，人很多时调用次数少得多。

| 接口 | 做什么 | 官方文档 |
|---|---|---|
| `export/simple_user` | 导出成员（基本字段） | [导出成员](https://developer.work.weixin.qq.com/document/path/94849) |
| `export/user` | 导出成员详情 | [导出成员详情](https://developer.work.weixin.qq.com/document/path/94851) |
| `export/department` | 导出部门 | [导出部门](https://developer.work.weixin.qq.com/document/path/94852) |
| `export/taguser` | 导出标签成员 | [导出标签成员](https://developer.work.weixin.qq.com/document/path/94853) |
| `export/get_result` | 用 jobid 取结果文件的下载地址 | [获取导出结果](https://developer.work.weixin.qq.com/document/path/94854) |

| 要点 | 说明 |
|---|---|
| 用哪个 Secret | 自建应用。导出成员、导出成员详情、导出部门在新 IP 上对通讯录同步停用了（《通讯录同步接口调整》） |
| 导出范围 | 各接口只返回自建应用有权限的数据（官方：导出成员「仅会返回有权限的人员列表」，导出部门「仅返回有权限的部门列表」，导出标签成员「要求对标签有读取权限」） |
| 文件是加密的 | 提交时要给一个 `encoding_aeskey`，下载回来的文件要用它解密（AES），比第 10 章多一步 |
| 取结果 | 官方：获取任务结果的调用身份需要与提交任务的一致，提交和取结果要用同一个 Secret 的 token |

## B.3 通讯录变更回调：有人变动时企业微信通知你

**是什么**：正文的程序都是「你去问企业微信」。回调反过来：在后台配一个你的服务器网址，通讯录有变化时，企业微信主动把事件推送到这个网址。

| 要点 | 说明 |
|---|---|
| 在哪里配 | 通讯录同步页面的「设置接收事件服务器」，要填 URL、Token、EncodingAESKey |
| 要准备什么 | 一台公网能访问的服务器和一个网站程序（比如 Python 的 Flask），能验证签名、解密推送内容（XML 格式） |
| 收到什么 | 事件类型 `change_contact`，`ChangeType` 是 `create_user`、`update_user`、`delete_user` 等（官方《成员变更通知》） |
| 重要限制 1 | 官方：对于 2022 年 8 月 15 号后通讯录助手新配置或修改的回调 URL，新增成员事件只回调 UserID / Department 两个字段；更新成员事件只在成员部门相关变更（所属部门、部门负责人等）或 UserId 变更时才触发，只回调 UserId / Department / NewUserId 三个字段。**只改姓名、职务不会通知你**。收到通知后要用自建应用的 `user/get` 再读详情 |
| 重要限制 2 | 官方：由通讯录同步助手通过 api 发起的新增成员等操作触发的事件，不回调给通讯录同步助手应用。也就是说，你用本书第 11–13、18 章的程序改的人，回调里收不到 |
| 什么时候用 | 需要实时同步到别的系统；不需要实时的话，每天定时跑一次第 7、10 章的程序比对就够了 |

官方文档：[成员变更通知](https://developer.work.weixin.qq.com/document/path/90970)。

## B.4 和数据库对接：以人事系统为准同步

**是什么**：公司的员工资料通常在人事系统的数据库里（比如 SQL Server 的员工表）。思路和第 17、18 章完全一样，只是数据来源从 CSV 换成数据库：用 Python 读出员工表，和企业微信比对，再调正文的接口新建部门、新增、修改。

```mermaid
graph TB
    A["Python 读员工表<br/>（如 pyodbc 连 SQL Server）"] --> B["sync_token：user/list_id<br/>取企业微信现有账号"]
    B --> C["比对：表里有、企业微信没有<br/>→ user/create"]
    C --> D["企业微信有、表里没有<br/>→ 先列名单，确认后禁用"]
```

| 要点 | 说明 |
|---|---|
| 读数据库 | Python 连 SQL Server 常用 `pyodbc`（需要装 ODBC 驱动），本书不讲 |
| 比对用什么 | 用 userid 比对（员工表里要有一列存企业微信账号），不要用姓名 |
| 手机号 | 2022 年 6 月 20 日以后新建的自建应用读不到手机号（第 9 章），没法比对；已激活成员的手机号接口也改不了（第 12 章）。和第 17、18 章一样，只在新增成员时用数据库里的手机号 |
| 先列名单再改 | 要禁用、删除的人先打印出来人工确认，确认后再执行（第 13 章） |
| 频率 | 批量调用时加等待（第 16 章 16.6） |
