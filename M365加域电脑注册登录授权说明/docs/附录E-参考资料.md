# 附录E　参考资料

## 这个附录有什么用

按主题列出本说明依据的微软官方文档，都在 2026-12 打开核对过。世纪互联版的 Entra 文档优先用 docs.azure.cn（中国区文档，地址和示例都是世纪互联版的）；Microsoft 365、Intune、Office、Graph 的文档在 learn.microsoft.com。「用在」一列由 `tools/apxE.py` 按各章实际引用自动生成。

## E.1 世纪互联版服务说明和地址

| 文档 | 用在 |
|---|---|
| [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet) | 第 4、9、15、23 章，附录 B、F |
| [为由世纪互联运营的 Office 365 设置您的组织](https://support.microsoft.com/zh-cn/office/o365-gallatin-adm/set-up-your-organization-for-office-365-operated-by-21vianet) | 第 18 章 |
| [由世纪互联运营的 Microsoft 365 - Service Descriptions](https://learn.microsoft.com/zh-cn/office365/servicedescriptions/office-365-platform-service-description/microsoft-365-operated-by-21vianet) | 第 1、3、9、16、20、21、22 章 |

## E.2 账号同步

| 文档 | 用在 |
|---|---|
| [Microsoft Entra Connect Sync：计划程序](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-sync-feature-scheduler) | 第 2、5、14 章，附录 D |
| [Microsoft Entra Connect：无缝单一登录](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-sso) | 第 5 章 |
| [Microsoft Entra Connect：设备选项](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-device-options) | 第 6 章 |
| [Microsoft Entra ID 中用户主体名称更改的规划和故障排除](https://learn.microsoft.com/zh-cn/entra/identity/hybrid/connect/howto-troubleshoot-upn-changes) | 第 18 章 |
| [Microsoft Entra UserPrincipalName 填充](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/plan-connect-userprincipalname) | 第 5、18 章 |
| [什么是 Microsoft Entra Connect。](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/whatis-azure-ad-connect) | 第 1、5 章 |
| [使用 Microsoft Entra Connect Sync 实现密码哈希同步](https://docs.azure.cn/zh-cn/entra/identity/hybrid/connect/how-to-connect-password-hash-synchronization) | 第 2、5 章 |

## E.3 设备注册和 PRT

| 文档 | 用在 |
|---|---|
| [Microsoft Entra 混合加入的手动配置](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-manual) | 第 4、6、14、19 章，附录 B |
| [Microsoft Entra 混合联接的目标部署](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-control) | 第 19 章 |
| [了解 Microsoft Entra ID 中的主刷新令牌（PRT）](https://docs.azure.cn/zh-cn/entra/identity/devices/concept-primary-refresh-token) | 第 1、2、7、8、11、12、13、17、22 章 |
| [什么是Microsoft Entra ID 中的设备标识？](https://docs.azure.cn/zh-cn/entra/identity/devices/overview) | 第 1 章 |
| [什么是Microsoft Entra注册的设备？](https://docs.azure.cn/zh-cn/entra/identity/devices/concept-device-registration) | 第 3 章 |
| [使用 dsregcmd 命令对设备进行故障排除](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-device-dsregcmd) | 第 3、6、7、10、11、13、14、17、19 章，第三部分导读，附录 A、C、F |
| [如何在 Microsoft Entra ID 中管理陈旧设备](https://docs.azure.cn/zh-cn/entra/identity/devices/manage-stale-devices) | 第 6、11 章，附录 D |
| [排查 Microsoft Entra 混合联接设备问题](https://docs.azure.cn/zh-cn/entra/identity/devices/troubleshoot-hybrid-join-windows-current) | 第 13、14 章，附录 A |
| [规划 Microsoft Entra 混合连接部署](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-plan) | 第 3、6、8、11、18、19、22 章，附录 D |
| [配置 Microsoft Entra 混合联接](https://docs.azure.cn/zh-cn/entra/identity/devices/how-to-hybrid-join) | 第 6 章 |

## E.4 应用登录、Office 授权

| 文档 | 用在 |
|---|---|
| [Configuration options for the Office Deployment Tool](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/office-deployment-tool-configuration-options) | 第 23 章 |
| [Microsoft 365 应用版中的许可和激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-licensing-activation-microsoft-365-apps) | 第 2、9、15、16、20、21、23 章，附录 F |
| [Microsoft 365 应用版的共享计算机激活概述](https://learn.microsoft.com/zh-cn/microsoft-365-apps/licensing-activation/overview-shared-computer-activation) | 第 9、21、22 章 |
| [Microsoft Edge 标识支持和配置](https://learn.microsoft.com/zh-cn/deployedge/microsoft-edge-security-identity) | 第 8、12 章 |
| [Microsoft Entra 身份验证和授权错误代码](https://learn.microsoft.com/zh-cn/entra/identity-platform/reference-error-codes) | 第 22 章，附录 A |
| [Office 部署工具支持的即点即用产品 ID](https://learn.microsoft.com/zh-cn/troubleshoot/microsoft-365-apps/office-suite-issues/product-ids-supported-office-deployment-click-to-run) | 第 23 章，附录 F |
| [Overview of the Office Deployment Tool](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/overview-office-deployment-tool) | 第 23 章 |
| [Overview of update channels for Microsoft 365 Apps](https://learn.microsoft.com/en-us/microsoft-365-apps/updates/overview-update-channels) | 第 23 章 |
| [Upgrade Office MSI versions to Microsoft 365 Apps](https://learn.microsoft.com/en-us/microsoft-365-apps/deploy/upgrade-from-msi-version) | 第 23 章 |
| [排查使用条件访问时的登录问题](https://docs.azure.cn/zh-cn/entra/identity/conditional-access/troubleshoot-conditional-access) | 第 17、22 章 |
| [重置Microsoft 365 企业应用版的激活状态](https://learn.microsoft.com/zh-cn/office/troubleshoot/activation/reset-office-365-proplus-activation-state) | 第 15、17 章 |

## E.5 Intune

| 文档 | 用在 |
|---|---|
| [Diagnose MDM enrollment failures](https://learn.microsoft.com/en-us/windows/client-management/mdm-diagnose-enrollment) | 第 10 章 |
| [Troubleshooting Windows device enrollment problems in Microsoft Intune](https://learn.microsoft.com/en-us/troubleshoot/mem/intune/device-enrollment/troubleshoot-windows-enrollment-errors) | 第 10 章 |
| [使用组策略自动注册 Windows 设备](https://learn.microsoft.com/zh-cn/windows/client-management/enroll-a-windows-10-device-automatically-using-group-policy) | 第 2、10、23 章 |
| [用于中国部署的网络终结点](https://learn.microsoft.com/zh-cn/intune/fundamentals/endpoints-china) | 第 4、10 章，附录 B |
| [由世纪互联运营的 Intune](https://learn.microsoft.com/zh-cn/intune/intune-service/fundamentals/china) | 第 10、23 章 |

## E.6 Microsoft Graph PowerShell

| 文档 | 用在 |
|---|---|
| [Use Microsoft Graph PowerShell authentication commands](https://learn.microsoft.com/zh-cn/powershell/microsoftgraph/authentication-commands) | 第 5、6、9 章，附录 D、F |
| [列出 subscribedSkus](https://learn.microsoft.com/zh-cn/graph/api/subscribedsku-list?view=graph-rest-1.0) | 附录 D |
| [删除设备](https://learn.microsoft.com/zh-cn/graph/api/device-delete?view=graph-rest-1.0) | 附录 D |
| [如何在 Microsoft Entra ID 中注册应用](https://docs.azure.cn/zh-cn/entra/identity-platform/quickstart-register-app) | 附录 D |
| [更新设备](https://learn.microsoft.com/zh-cn/graph/api/device-update?view=graph-rest-1.0) | 附录 D |

## E.7 其他

| 文档 | 用在 |
|---|---|
| [Command line version of Get Help](https://learn.microsoft.com/en-us/troubleshoot/microsoft-365/admin/miscellaneous/get-help-command-line-overview) | 第 15 章 |
| [Microsoft Support and Recovery Assistant (SaRA) command-line utility removal from Windows](https://support.microsoft.com/en-us/servicing/os/windows/docs/2026/03/microsoft-support-and-recovery-assistant-sara-command-line-utility-removal-from-windows) | 第 15 章 |
| [Office LTSC 2021 - Microsoft Lifecycle](https://learn.microsoft.com/en-us/lifecycle/products/office-ltsc-2021) | 第 20 章 |
| [Office LTSC 2024 - Microsoft Lifecycle](https://learn.microsoft.com/en-us/lifecycle/products/office-ltsc-2024) | 第 20 章 |

## 参考资料

本附录本身就是参考资料清单，见上面各表。
