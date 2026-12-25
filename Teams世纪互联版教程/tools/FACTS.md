# 全书统一的事实和说法（写每章前先读）

来源：[Teams operated by 21Vianet - Service Descriptions](https://learn.microsoft.com/en-us/office365/servicedescriptions/office-365-platform-service-description/teams-operated-by-21vianet)（2026-12-15 更新，2026-12 查阅）。下面是这份官方说明的中文摘要，正文写功能有无时以此为准。

## 世纪互联版能用（官方写 Yes）

- 客户端：Windows 桌面客户端、网页版、手机 App（安卓/iOS）、Mac；多账号登录；VDI。
- 团队和频道：创建和管理团队、标准频道、专用频道、标记（Tags）、团队最多 1 万成员；同云来宾（B2B）、跨云来宾。
- 聊天：一对一聊天（支持跨租户、跨云）、群聊。
- 文件：在聊天/频道里添加图片和文件、共享文件链接、从本地或 OneDrive 上传、查看频道文件；Office 文件在浏览器或桌面应用中打开。
- 应用：Word/PowerPoint/Excel/SharePoint 一方应用（功能有限）、固定应用、Teams 应用商店、网站选项卡、一方机器人、消息扩展、公司自己开发的应用（LOB）、Power BI（不支持 Power BI 通知、自适应卡片、通过 Teams 共享 Power BI 内容）。
- 搜索：跨团队搜索内容、频道内和频道间搜索、在消息和群聊中搜索、搜索人员、搜索文件。
- 通知：活动（@提及、点赞）、在线状态。
- 会议和通话（**都只限音视频，不含电话号码**）：群组通话、一对一通话（支持跨租户、跨云）、立即开会、预约会议、在 Teams 日历里创建/编辑/取消会议、共享桌面和窗口、会议录制、会议选项（**可配置项有限**）、最多 1000 名参会者、匿名入会、同云外部访问会议、跨云身份验证会议、会议转录、实时字幕、背景虚化和自定义背景、会议 ID。
- 管理和合规：管理中心、PowerShell、Graph API（部分）、聊天和频道保留策略、手动敏感度标签、审核、电子数据展示（标准）、DLP 和客户管理密钥（需 E5 信息保护与治理）、批量策略分配、组策略分配、通话质量仪表板、通话分析、Intune MAM/MDM、使用情况报告。

## 世纪互联版没有（官方写 No）

- 共享频道；团队 2.5 万成员。
- 音频会议（拨入）、直接路由、Teams 电话（Voice / Teams Phone）——**不能拨打或接听普通电话号码**。
- 直播活动、市政厅（Town hall）、网络研讨会（Webinar）。
- 按需翻译。
- 白板（Whiteboard）、新版会议笔记（Meeting notes）、云视频互通（CVI）。
- Forms、OneNote、PDF 应用、Shifts、Power Automate 连接器、Dataverse for Teams、应用模板、第三方应用、第三方机器人、管理员管理的侧载。
- **会后出勤报告**（会议进行中可以下载出勤报告，会后不能）。
- Teams 持续访问评估（CAE）。
- 会议室设备（Android/Windows Teams Rooms）、Teams Panel、Teams Phone 设备（国际版的 Windows 会议室设备可以作为匿名跨云参会者加入世纪互联版会议）。
- Copilot（服务说明未列出，世纪互联版 Microsoft 365 没有 Copilot）。

## 需要特别说明的

- **Word、Excel、PowerPoint 不能在 Teams 里直接打开**（官方脚注 10），只能在浏览器或桌面应用中打开。
- Planner 不能在专用频道中使用（脚注 2）。
- 手机推送通知：官方说明支持小米、OPPO、华为、荣耀手机，其他安卓手机还在开发中（脚注 1）；iPhone 正常。
- 跨云（和国际版用户）：一对一文字聊天、一对一语音和视频通话、跨云会议（匿名或身份验证加入）、跨云来宾。需要**双方公司**的 IT 在 Teams 管理中心「外部访问」里允许对方域名；跨云会议的匿名加入要双方都允许匿名入会。来源：[Cross-Cloud Communications between the 21Vianet Teams in China and the Worldwide Teams](https://techcommunity.microsoft.com/blog/microsoftteamssupport/cross-cloud-communications-between-the-21vianet-teams-in-china-and-the-worldwide/3909302)、[Meet with people in other Microsoft 365 cloud environments](https://learn.microsoft.com/en-us/microsoftteams/cross-cloud-meetings)。
- 官方没有列出的功能（例如分组讨论室、PowerPoint Live、Loop、审批、Planner 在标准频道）：写到时查官方文档；查不到明确说明的，写「世纪互联版是否提供以你的 Teams 里实际显示为准；如果找不到这个按钮，可以……（替代做法）」，不要断言有或没有。

## 网址

- 登录页：`https://login.partner.microsoftonline.cn`（界面上显示的登录地址以 partner.microsoftonline.cn 结尾）。
- Microsoft 365 门户：`https://portal.partner.microsoftonline.cn`（管理中心也从这里进入）。
- OneDrive / SharePoint：`https://<公司>-my.sharepoint.cn`、`https://<公司>.sharepoint.cn`；示例：`https://sample-my.sharepoint.cn`、`https://sample.sharepoint.cn`。
- Teams 网页版：`https://teams.microsoftonline.cn`（官方 [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/enterprise/urls-and-ip-address-ranges-21vianet) 里 Teams 的地址是 `*.teams.microsoftonline.cn, teams.microsoftonline.cn`，2026-07-31 更新）；也可以从 Microsoft 365 门户左上角的应用启动器进入。
- Teams 管理中心：写第 65 章时查官方文档确认；确认不了就写「从 Microsoft 365 管理中心左边的『所有管理中心』→『Teams』进入」。

## 统一说法

| 用这个 | 不用这个 |
|---|---|
| 世纪互联版 | 中国版、21V 版（第 2 章说明一次「也叫中国版」） |
| 国际版 | 全球版、海外版 |
| 新版 Teams | New Teams |
| 工作账号 | 公司账号、企业账号 |
| 帖子 | 频道消息（第 26 章说明一次） |
| 组织者、演示者、参与者 | 主持人 |
| 公司 IT | 网管、管理员（员工部分） |
| 应用栏（左侧那一列） | 侧边栏、导航栏 |
| 「…」（设置及其他） | 三个点 |

## 示例数据

- 公司「示例科技」，域名 sample.com.cn。
- 张三 zhangsan@sample.com.cn（销售部，电脑 ZHANGSAN-PC）；李四 lisi@（销售部经理，团队「销售部」的所有者）、王五 wangwu@、赵六 zhaoliu@（销售部）；王小明 wangxm@（财务部）；IT 管理员孙七 sunqi@sample.com.cn。
- 团队「销售部」（公开或私有均可，频道：常规、报价、售后）；团队「新产品项目组」（私有，有专用频道「预算」）。
- 外部公司「合作伙伴公司」partner.com.cn（也用世纪互联版，联系人陈经理 chen@partner.com.cn）；国际版客户「Global Trading」globaltrading.com（联系人 Tom Lee tom.lee@globaltrading.com）。
- 每周一 9:00「销售部周例会」。

## 跨云会议（管理员，第 73 章用）

来源：[Meet with people in other Microsoft 365 cloud environments](https://learn.microsoft.com/en-us/microsoftteams/cross-cloud-meetings)（2026-08-07 更新）。
- 三种跨云入会方式：跨云会议连接（身份验证）、来宾账号、匿名。
- 跨云会议连接不需要配置外部访问；用 Microsoft Entra 跨租户访问设置里的组织关系。
- 世纪互联版属于 Microsoft Azure China 云；和国际版（Azure Commercial）跨云，先在 Teams 管理中心「会议」→「会议设置」→「Microsoft 云设置」打开对方的云。
- 添加连接：「会议」→「会议设置」→「跨云会议」→「添加」，输入对方租户 ID 或域名，开「入站连接」「出站连接」。
- 对方组织也要做同样的配置。
- 对方租户强制 MFA 时可能报 AADSTS90072，建议在跨租户访问设置里信任对方的 MFA。
- Azure Government（GCC High、DoD）不能和 Azure China 建跨云会议连接。

## 补充（第 50–58 章写作时核实）

- 已保存的消息：保存过至少一条后，聊天（或「聊天和频道」）列表顶部出现「已保存」（[在 Microsoft Teams 中保存聊天或频道消息](https://support.microsoft.com/zh-cn/teams/chat/save-a-chat-or-channel-message-in-microsoft-teams)）。
- 斜杠命令：微软现行列表里没有 /unread、/saved、/mentions；内置命令只在桌面版可用（[使用 Microsoft Teams 中的命令](https://support.microsoft.com/zh-cn/teams/chat/use-commands-in-microsoft-teams)）。
- 手机通知默认：不管是否在用电脑，手机都弹；「阻止通知 → 在其他设备上处于活动状态时」打开后电脑在用时手机不弹，几分钟不活动后手机弹；来电不受影响（[Microsoft Teams 移动应用中的通知疑难解答](https://support.microsoft.com/zh-cn/office/troubleshoot-notifications-for-teams-mobile-apps-6d125ac2-e440-4fab-8e4c-2227a52d460c)）。
- 清除缓存：新版 Teams 用 Windows 设置 → 已安装的应用 → Microsoft Teams → 高级选项 → 重置，或删除 %userprofile%\appdata\local\Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams；**消息丢失、聊天记录不加载、团队不显示、未读数不对时官方不建议清缓存**（[清除 Teams 客户端缓存](https://learn.microsoft.com/zh-cn/troubleshoot/microsoftteams/teams-administration/clear-teams-cache)）。
- 会议转移到其他设备：「转移到此设备」「添加此设备」「在我的所有设备上退出」（[在第二个设备上加入 Microsoft Teams 会议](https://support.microsoft.com/zh-cn/teams/meetings/join-a-microsoft-teams-meeting-on-a-second-device)）。
