# 附录 B 本书没讲的通讯录功能

正文两小时只讲了逐个读写成员、部门、标签。下面三类功能也常用，这里只说它们是什么、什么时候用、用哪个 Secret、要注意什么，不展开代码。接口细节以官方文档为准。

## B.1 异步批量导入：一次导入几千人

**是什么**：把成员或部门写成一个 CSV 文件，先上传给企业微信，再让它在后台慢慢处理。提交后马上返回一个任务 ID（jobid），过一会儿用 jobid 查进度和每一行的结果。

| 接口 | 做什么 | 官方文档 |
|---|---|---|
| `batch/syncuser` | 增量更新成员：文件里有的人新增或修改，没有的人不动 | [增量更新成员](https://developer.work.weixin.qq.com/document/path/90980) |
| `batch/replaceuser` | 全量覆盖成员：**文件里没有的人会被删除** | [全量覆盖成员](https://developer.work.weixin.qq.com/document/path/90981) |
| `batch/replaceparty` | 全量覆盖部门 | [全量覆盖部门](https://developer.work.weixin.qq.com/document/path/90982) |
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
| 什么时候用 | 一次要处理几百上千人；人少时用正文第 11–13 章逐个调更容易看清每个人的结果 |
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
| 导出范围 | 官方权限说明：仅会返回有权限的人员列表，也就是自建应用的可见范围 |
| 文件是加密的 | 提交时要给一个 `encoding_aeskey`，下载回来的文件要用它解密（AES），比第 10 章多一步 |
| 取结果 | 官方：获取任务结果的调用身份需要与提交任务的一致，提交和取结果要用同一个 Secret 的 token |

## B.3 通讯录变更回调：有人变动时企业微信通知你

**是什么**：正文的程序都是「你去问企业微信」。回调反过来：在后台配一个你的服务器网址，通讯录有变化（新增成员、修改、删除、部门变动）时，企业微信主动把事件推送到这个网址。

| 要点 | 说明 |
|---|---|
| 在哪里配 | 通讯录同步页面的「设置接收事件服务器」，要填 URL、Token、EncodingAESKey |
| 要准备什么 | 一台公网能访问的服务器和一个网站程序（比如 Python 的 Flask），能验证签名、解密推送内容（XML 格式） |
| 收到什么 | 事件类型 `change_contact`，`ChangeType` 是 `create_user`、`update_user`、`delete_user` 等（官方《成员变更通知》） |
| 重要限制 | 官方：对于 2022 年 8 月 15 号后通讯录助手新配置或修改的回调 URL，成员属性只回调 UserID / Department 两个字段。收到通知后要用自建应用的 `user/get` 再读详情 |
| 什么时候用 | 需要实时同步到别的系统；不需要实时的话，每天定时跑一次第 7、10 章的程序比对就够了 |

官方文档：[成员变更通知](https://developer.work.weixin.qq.com/document/path/90970)。

## B.4 和数据库对接：以人事系统为准同步

**是什么**：公司的员工资料通常在人事系统的数据库里（比如 SQL Server 的员工表）。用 Python 读出员工表，和企业微信比对，再调正文的接口新增、修改、禁用。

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
| 手机号 | 自建应用读不到手机号（第 9 章），比对手机号时以数据库为准 |
| 先列名单再改 | 要禁用、删除的人先打印出来人工确认，确认后再执行（第 13 章） |
| 频率 | 批量调用时加等待（第 16 章 16.6） |
