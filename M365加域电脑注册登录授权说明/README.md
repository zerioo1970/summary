# 世纪互联版 Microsoft 365 E3：加域电脑的注册、登录与授权说明

公司电脑加入了本地域（AD），员工用域账号登录 Windows 以后，Office、Edge、Teams、OneDrive 为什么能自动登录，许可证是怎样检查的，IT 为什么要清理「重复的设备记录」？这份说明先把从开机到 Office 激活的整个过程讲一遍，再逐步讲每一步的原理和具体操作，最后按现象列出常见问题和处理办法。

每一节小节的内容见 [详细目录](详细目录.md)。

**整份打印或离线阅读**：[下载 PDF 版](M365加域电脑注册登录授权说明.pdf)（第 1–23 章 + 附录 A–F，带目录页码和书签；改完文档后运行 `bash tools/pdf.sh` 重新生成）。

**只想知道这台电脑能不能装 Office**：用[附录F　一键检查脚本](docs/附录F-一键检查脚本.md)，双击运行，约 1 分钟给出结论、原因和解决办法。

## 版本基线

> 云服务：世纪互联运营的 Microsoft 365（Microsoft 365 operated by 21Vianet），许可证 Microsoft 365 E3 或 Office 365 E3（两者区别见第 9 章）
> 身份：本地 Active Directory + Microsoft Entra Connect 同步到世纪互联版 Microsoft Entra ID
> 电脑：Windows 11，已加入公司域，并完成 Microsoft Entra 混合加入
> 应用：Microsoft 365 应用（Word、Excel、Outlook 等）、Microsoft Edge、新版 Teams、OneDrive
> 设备管理：Intune operated by 21Vianet（公司启用时）
> 注意：Office 365 E3 不含 Intune 和 Microsoft Entra ID P1，用它的公司第 10 章（Intune）和第 22 章原因二（条件访问）不适用
> 依据：微软官方文档（docs.azure.cn 的世纪互联版 Entra 文档、learn.microsoft.com 的 21Vianet 服务说明和地址清单），2026-12 查阅

## 写给谁

| 读者 | 重点看 | 说明 |
|---|---|---|
| 公司普通员工 | 第 1–4 章、第 7–9 章、第三部分、附录 C、F | 看懂自己电脑的状态，会用 `dsregcmd /status` 自查，遇到问题知道怎么处理、要给 IT 提供什么信息 |
| IT 管理员 | 全部，特别是第 5、6、9、10、23 章和附录 D | 第 4、5、6、9、10 章有「IT 管理员」小节，写管理中心菜单和 PowerShell 命令；第三部分每章也写了 IT 要做的步骤 |

每个操作步骤都标明**谁来做**（员工 / IT 管理员）和**在哪里执行**：

| 写法 | 含义 |
|---|---|
| `C:\Users\zhangsan>` | 员工电脑上的普通命令提示符 |
| `C:\Windows\system32>` | 以管理员身份运行的命令提示符 |
| `PS C:\Users\zhangsan>` | 员工电脑上的 PowerShell |
| 代码块标着 `powershell` | 在 PowerShell 里运行。代码块里不带提示符，可以直接复制；谁在哪台电脑上运行，写在代码块上方 |

## 写法

- 正文章节结构：这一章解决什么问题 → 开始之前 → 正文（原理 → 操作步骤 → 看到什么算做对）→ ⚠ 常见问题 → 📌 一句话总结 → 参考资料 → 下一章。
- 问题都按 **现象 → 原因 → 处理步骤 → 怎样算处理好 → 怎样预防** 写。
- 原理用 Mermaid 流程图；Windows「设置」、Edge、Office 等界面用 HTML 画的示意图，图下注明「示意图，与真实界面可能有细节差异」。
- 命令输出按微软官方文档给出的格式整理，字段名与真实输出一致；具体数值（编号、时间）是示例。
- 示例数据：公司「示例科技」，员工张三 `zhangsan@sample.com.cn`，电脑 `ZHANGSAN-PC`，本地域 `corp.sample.com.cn`（NetBIOS 名 `SAMPLE`），IT 管理员孙七 `sunqi@sample.com.cn`。这些都是虚构的，以你们公司 IT 提供的为准。

## 文件命名

- 正文：`docs/第NN章-标题.md`；附录：`docs/附录X-标题.md`。
- 图片：`docs/images/chNN-序号-中文名.png`（附录用 `apxX-`），源文件在 `tools/fig/src/`。

## 阅读路径

| 路径 | 章节 | 用时 |
|---|---|---|
| 只想知道能不能装 Office | 附录 F：双击运行检查脚本 | 约 5 分钟 |
| 员工快速了解 | 第 1、2、7、8 章 + 附录 C | 约 1 小时 |
| 员工完整 | 第 1–23 章 + 附录 A、C、F | 约 4 小时 |
| IT 管理员 | 全部 | 约 6 小时 |
| 遇到问题时 | 直接看第三部分对应的章，或附录 C 的「按现象查找」 | 每章约 15 分钟 |

## 进度

| 部分 | 章节 | 状态 |
|---|---|---|
| 一　整体原理和过程 | 第 01–04 章 | ✅ 已完成 |
| 二　每一步的原理和操作 | 第 05–10 章 | ✅ 已完成 |
| 三　常见问题和解决办法 | 第 11–22 章 | ✅ 已完成 |
| 四　补充操作 | 第 23 章 | ✅ 已完成 |
| 附录 | 附录 A–F | ✅ 已完成 |

## 目录

### 第一部分　整体原理和过程

- [第01章　涉及哪几方](docs/第01章-涉及哪几方.md)：本地域控制器、同步服务器、世纪互联版 Entra ID、员工电脑、许可证服务、Intune 各自做什么
- [第02章　从开机到 Office 激活的完整过程](docs/第02章-从开机到Office激活的完整过程.md)：六个环节串成一张图
- [第03章　容易混淆的几个概念](docs/第03章-容易混淆的几个概念.md)：几种「加入」和「注册」、三种「同步」、身份验证和授权
- [第04章　网络通讯方式和要放行的地址](docs/第04章-网络通讯方式和要放行的地址.md)：只从内部向外连 443，世纪互联版地址清单

### 第二部分　每一步的原理和操作

- [第05章　账号同步](docs/第05章-账号同步.md)：Entra Connect 怎样把域账号同步到云端，UPN 后缀为什么要一致
- [第06章　设备混合加入](docs/第06章-设备混合加入.md)：SCP、计算机对象、设备证书，一台电脑只应有一条记录
- [第07章　登录 Windows 拿到 PRT](docs/第07章-登录Windows拿到PRT.md)：PRT 怎样产生、怎样续期，用 dsregcmd 确认
- [第08章　应用自动登录](docs/第08章-应用自动登录.md)：WAM 怎样用 PRT 换令牌，Edge「选择帐户」，弹窗怎么选
- [第09章　许可证授权和 Office 安装](docs/第09章-许可证授权和Office安装.md)：E3 里的 Microsoft 365 应用，安装前 5 项检查，激活过程
- [第10章　Intune 注册和设备管理](docs/第10章-Intune注册和设备管理.md)：自动注册原理，怎样查看，世纪互联版的差异

### 第三部分　常见问题和解决办法

- [第11章　同一台电脑既有混合加入又有已注册记录](docs/第11章-同一台电脑既有混合加入又有已注册记录.md)
- [第12章　Edge 没有「选择帐户」，要求手动输入账号](docs/第12章-Edge没有「选择帐户」，要求手动输入账号.md)
- [第13章　AzureAdPrt 显示 NO](docs/第13章-AzureAdPrt显示NO.md)
- [第14章　执行 dsregcmd /leave 后 AzureAdJoined 一直是 NO](docs/第14章-执行dsregcmdleave后AzureAdJoined一直是NO.md)
- [第15章　Office 提示找不到许可证，无法激活](docs/第15章-Office提示找不到许可证，无法激活.md)
- [第16章　门户里找不到「安装 Office」按钮](docs/第16章-门户里找不到「安装Office」按钮.md)
- [第17章　Office、Teams、OneDrive 反复要求登录](docs/第17章-Office、Teams、OneDrive反复要求登录.md)
- [第18章　登录名后缀是 .local，云端不认](docs/第18章-登录名后缀是.local，云端不认.md)
- [第19章　电脑注册到了错误的租户或国际版](docs/第19章-电脑注册到了错误的租户或国际版.md)
- [第20章　Office 进入功能受限模式](docs/第20章-Office进入功能受限模式.md)
- [第21章　Office 激活的电脑超过 5 台](docs/第21章-Office激活的电脑超过5台.md)
- [第22章　用本机账户登录 Windows 时 Office 激活不了](docs/第22章-用本机账户登录Windows时Office激活不了.md)

### 第四部分　补充操作

- [第23章　离线安装 Office 和确认 Intune 推送状态](docs/第23章-离线安装Office和确认Intune推送状态.md)：确认 Intune 已同步和 Office 推送成功，用 Office 部署工具离线安装，装好后联网激活

### 附录

- [附录A　dsregcmd /status 字段速查](docs/附录A-dsregcmdstatus字段速查.md)
- [附录B　世纪互联版网址清单](docs/附录B-世纪互联版网址清单.md)
- [附录C　员工自查清单和报修信息](docs/附录C-员工自查清单和报修信息.md)
- [附录D　给 IT 管理员的后台操作](docs/附录D-给IT管理员的后台操作.md)
- [附录E　参考资料](docs/附录E-参考资料.md)
- [附录F　一键检查脚本](docs/附录F-一键检查脚本.md)：双击运行，判断能不能安装 Office，列出原因和解决办法
