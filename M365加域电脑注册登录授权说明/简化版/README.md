# 世纪互联版 Microsoft 365 E3：加域电脑的注册、登录与授权（简化版）

这是[完整版](../README.md)的简化版：前 3 章讲清楚原理、流程和安装 Office，后面全部是故障分析和处理。完整版保留每一步更细的原理、IT 配置步骤和更多常见问题，需要时到完整版查。

## 这份说明适用于什么环境

| 项目 | 内容 |
|---|---|
| 云服务 | 世纪互联运营的 Microsoft 365，许可证 Microsoft 365 E3 或 Office 365 E3 |
| 身份 | 本地 Active Directory，用 Microsoft Entra Connect 同步到世纪互联版 Microsoft Entra ID |
| 电脑 | Windows 11，已加入公司域，并完成 Microsoft Entra 混合加入 |
| 设备管理 | Intune（公司启用时）。Office 365 E3 不含 Intune 和条件访问，故障 12 的条件访问部分不适用 |
| 示例数据 | 公司「示例科技」，员工张三 `zhangsan@sample.com.cn`，电脑 `ZHANGSAN-PC`，域 `SAMPLE` |

你们公司的情况和这里不一样时，先问 IT。

## 怎样读

| 想做什么 | 看哪里 |
|---|---|
| 弄懂原理和流程 | 第 1 章、第 2 章 |
| 确认能不能装 Office、怎么装 | 第 3 章（3.1 节六个条件，3.2 节一键检查） |
| 遇到问题 | 先看[故障定位](docs/故障00-故障定位.md)，按现象找到对应的故障 |

## 目录

### 原理和流程

- [第1章　原理：加域电脑怎样自动登录、自动激活 Office](docs/第1章-原理.md)：六方、几个关键词、六个环节的完整流程图
- [第2章　怎样确认每个环节已经完成](docs/第2章-流程和确认方法.md)：dsregcmd、门户、Word、Intune 怎么看
- [第3章　安装 Office：条件、检查和三种装法](docs/第3章-安装Office.md)：六个条件、一键检查脚本、门户 / Intune / 离线安装

### 故障分析和处理

- [故障定位：从现象找到出问题的环节](docs/故障00-故障定位.md)：故障定位表、预防清单
- [故障 1　同一台电脑既有混合加入又有已注册记录](docs/故障01-同一台电脑既有混合加入又有已注册记录.md)
- [故障 2　Edge 没有「选择帐户」，要求手动输入账号](docs/故障02-Edge没有「选择帐户」，要求手动输入账号.md)
- [故障 3　AzureAdPrt 显示 NO](docs/故障03-AzureAdPrt显示NO.md)
- [故障 4　执行 dsregcmd /leave 后 AzureAdJoined 一直是 NO](docs/故障04-执行dsregcmdleave后AzureAdJoined一直是NO.md)
- [故障 5　Office 提示找不到许可证，无法激活](docs/故障05-Office提示找不到许可证，无法激活.md)
- [故障 6　门户里找不到「安装 Office」按钮](docs/故障06-门户里找不到「安装Office」按钮.md)
- [故障 7　Office、Teams、OneDrive 反复要求登录](docs/故障07-Office、Teams、OneDrive反复要求登录.md)
- [故障 8　登录名后缀是 .local，云端不认](docs/故障08-登录名后缀是.local，云端不认.md)
- [故障 9　电脑注册到了错误的租户或国际版](docs/故障09-电脑注册到了错误的租户或国际版.md)
- [故障 10　Office 进入功能受限模式](docs/故障10-Office进入功能受限模式.md)
- [故障 11　Office 激活的电脑超过 5 台](docs/故障11-Office激活的电脑超过5台.md)
- [故障 12　用本机账户登录 Windows 时 Office 不能自动激活](docs/故障12-用本机账户登录Windows时Office不能自动激活.md)
- [故障 13　Edge 头像登录时提示「目前无法使你登录」，错误代码 20、17、0](docs/故障13-Edge登录提示错误代码20、17、0.md)

### 附录

- [附录A　给 IT 管理员的后台操作](docs/附录A-给IT管理员的后台操作.md)：Graph PowerShell、处理重复设备记录、删除前的安全检查
- [附录B　世纪互联版网址清单](docs/附录B-世纪互联版网址清单.md)

## 文件说明

- 故障 1–13 和附录 A、B 由 `tools/simplify.py` 从完整版生成：改了完整版第 11–22 章或附录 B、D 后，运行 `python3 tools/simplify.py` 更新。第 1–3 章、故障定位和本页是手写的。
- 两张图由 `简化版/tools/mkfig.py` 从完整版的图转换，再用 `bash 简化版/tools/shot.sh` 截图。
- PDF：`bash tools/pdf.sh 简化版`。
