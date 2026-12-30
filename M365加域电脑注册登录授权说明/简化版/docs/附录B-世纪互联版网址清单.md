# 附录B　世纪互联版网址清单

## 这个附录有什么用

集中列出本说明用到的世纪互联版网址：员工常用的门户，IT 用的管理中心，以及防火墙、代理要放行的地址。地址取自微软官方文档（2026-12 查阅）。**地址会调整，IT 放行时以官方最新清单为准**。

## B.1 员工常用

| 用途 | 地址 |
|---|---|
| Microsoft 365 门户（看订阅、安装 Office、注销设备） | `https://portal.partner.microsoftonline.cn`，打开后会自动跳转到新地址 `https://microsoft365.microsoftonline.cn`（地址后面带 `?auth=2` 表示用工作账号登录），两个都可以用 |
| 登录页 | `https://login.partner.microsoftonline.cn` |
| Teams 网页版 | `https://teams.microsoftonline.cn` |
| Intune 公司门户网站（公司启用时） | `https://portal.manage.microsoftonline.cn` |

## B.2 IT 管理员用

| 用途 | 地址 |
|---|---|
| Microsoft 365 管理中心 | 从 `https://portal.partner.microsoftonline.cn` 登录后进入「管理」 |
| Microsoft Entra 管理中心 | `https://entra.microsoftonline.cn` |
| Microsoft Intune 管理中心 | `https://intune.microsoftonline.cn` |
| Azure 门户（世纪互联版） | `https://portal.azure.cn` |
| Graph PowerShell 连接 | `Connect-MgGraph -Environment China -ClientId <应用ID> -TenantId <租户ID>`（要用公司自己注册的应用，见附录 A 的 A.1 节） |
| 地址清单 Web 服务 | `https://endpoints.office.com/endpoints/China?clientrequestid=<GUID>` |

## B.3 设备混合加入和登录

来源：docs.azure.cn《Microsoft Entra 混合加入的手动配置》。这些地址**不要做 SSL 检查**，并且要让电脑的系统账户也能访问。

| 地址 | 用途 |
|---|---|
| `https://enterpriseregistration.windows.net` | 设备注册发现 |
| `https://enterpriseregistration.partner.microsoftonline.cn` | 世纪互联版设备注册服务 |
| `https://login.partner.microsoftonline.cn` | 世纪互联版登录 |
| `https://device.login.partner.microsoftonline.cn` | 设备登录 |
| `https://autologon.hybridauth.microsoft.cn` | 无缝单一登录（使用时才需要） |
| 公司的 AD FS 地址 | 联合登录（使用时才需要） |

## B.4 Office 安装和激活

来源：learn.microsoft.com《由世纪互联运营的 Microsoft 365 的 URL 和 IP 地址范围》（2026-07-31 更新），TCP 443 和 80。

| 地址 | 用途 |
|---|---|
| `officecdn.microsoft.com` | 下载 Office 安装文件 |
| `officeclient.microsoft.com` | Office 客户端配置、激活 |
| `activation.sls.microsoft.com` | 激活 |
| `crl.microsoft.com` | 证书吊销列表检查 |
| `odc.officeapps.live.com` | Office 客户端服务 |
| `*.cdn.office.net`、`shellprod.msocdn.com` | 界面资源 |
| `*.msauth.cn`、`*.msftauth.cn`、`*.msauthimages.cn`、`*.msftauthimages.cn`、`login.microsoftonline.com` | 登录页资源和发现 |
| `*.auth.microsoft.cn`、`login.partner.microsoftonline.cn`、`microsoftgraph.chinacloudapi.cn` | 登录、Graph |
| `*.partner.microsoftonline.cn`、`*.microsoftonline.cn` | 门户和通用服务 |
| `*.chinacloudapi.cn`（含 dsregcmd 里 `Idp` 的 `login.chinacloudapi.cn`）、`*.windowsazure.cn` 等 | 通用服务（官方清单 ID 7） |
| `*.onmschina.cn` | 通用服务（ID 8） |
| `*.partner.microsoftonline-p.cn` | 通用服务（ID 9） |
| `*.partner.office365.cn`、`*.sovcloud.cn`、`*.sovcloud-static.cn`、`*.sovcloud-usercontent.cn` | 通用服务 |

上表只摘了和本说明有关的部分，防火墙配置请下载官方完整清单（JSON）。

离线安装（完整版第 23 章）时：下载电脑要能打开微软下载中心和 `officecdn.microsoft.com`；员工电脑可以连不上 `officecdn.microsoft.com`（但装好后收不到更新，除非 IT 配置了从共享盘更新），`officeclient.microsoft.com`、`activation.sls.microsoft.com` 和登录地址必须放行。

## B.5 各应用

| 应用 | 地址 |
|---|---|
| Exchange Online（Outlook） | `partner.outlook.cn`、`*.partner.outlook.cn` |
| SharePoint、OneDrive | `*.sharepoint.cn`、`*.wns.windows.com` |
| Teams | `*.teams.microsoftonline.cn`、`teams.microsoftonline.cn`；媒体用 UDP 3478–3481 |
| Office 网页版 | `*.partner.officewebapps.cn`、`<租户>.officewebapps.cn` |

## B.6 Intune

来源：learn.microsoft.com《用于中国部署的网络终结点》。

| 地址 | 用途 |
|---|---|
| `*.manage.microsoftonline.cn` | Intune 客户端通讯（HTTP 80 和 HTTPS 443） |
| `https://enterpriseregistration.partner.microsoftonline.cn` | 设备注册 |
| `https://login.chinacloudapi.cn/` | 身份验证 |
| `https://microsoftgraph.chinacloudapi.cn` | Graph |
| Windows 推送通知服务（WNS），按微软《支持 WNS 流量的企业防火墙和代理配置》放行 | 设备操作推送 |
| `imeswdsc-afd-pri.manage.microsoft.com`、`imeswdsc-afd-sec.manage.microsoft.com`、`imeswdsc-afd-hotfix.manage.microsoft.com` | 用 Intune 推送 Win32 应用和 PowerShell 脚本（注意是 `.com`） |
| `https://syncservice.partner.microsoftonline.cn`、`https://mooncake.ecs.office.com` | Intune 依赖的合作伙伴服务 |

官方还说明：代理要同时支持 HTTP 80 和 HTTPS 443，部分任务要求不经身份验证就能访问 `manage.microsoft.com`。

## 参考资料

- [URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/networking/urls-and-ip-address-ranges-21vianet)（2026-12 查阅）
- [Microsoft Entra 混合加入的手动配置](https://docs.azure.cn/zh-cn/entra/identity/devices/hybrid-join-manual)（2026-12 查阅）
- [用于中国部署的网络终结点](https://learn.microsoft.com/zh-cn/intune/fundamentals/endpoints-china)（2026-12 查阅）
