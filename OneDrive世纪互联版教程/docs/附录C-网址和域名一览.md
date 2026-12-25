# 附录C　网址和域名一览

## C.1 员工常用的网址

在浏览器里输入、或者加入收藏夹（第 4 章 4.5 节）。"公司名"部分每家公司不同，示例科技是 `sample`，你们公司的看自己 OneDrive 网页的地址栏（第 3 章 3.2 节）。

| 用途 | 世纪互联版网址 | 说明 |
|---|---|---|
| Office 门户（总入口） | `https://portal.partner.microsoftonline.cn` | 最常用，从这里进入 OneDrive、Word、Excel |
| 我的 OneDrive | `https://公司名-my.sharepoint.cn` | 例如 `https://sample-my.sharepoint.cn` |
| 团队的 SharePoint | `https://公司名.sharepoint.cn` | 部门、项目的团队文件 |
| Outlook 网页版 | `https://partner.outlook.cn` | 网页收发工作邮件 |
| 安全信息（手机验证等） | `https://mysignins.windowsazure.cn/security-info` | 改手机号、加备用验证方式（第 38 章） |
| 登录页 | `https://login.partner.microsoftonline.cn` | 一般不用手输，会自动跳转 |

## C.2 怎样分辨真假网址

| 网址的结尾 | 是什么 |
|---|---|
| `microsoftonline.cn`、`sharepoint.cn`、`outlook.cn`、`windowsazure.cn` | 世纪互联版官方，可以登录 |
| `microsoftonline.com`、`sharepoint.com`、`office.com` | 国际版官方，世纪互联账号登录不了（第 2 章） |
| `live.com`、`onedrive.live.com`、`1drv.ms` | 个人版 |
| 其他结尾，或者用一串数字做网址 | **可能是仿冒网站，不要输入密码**（第 3 章 3.5 节） |

看网址时，看 `https://` 后面、第一个 `/` 前面那部分的**结尾**。

## C.3 公司网络需要放行的域名（给 IT）

OneDrive 世纪互联版主要用到的域名（⚠️ 摘自微软文档，清单会更新，以下面链接里的最新版本为准）：

| 域名 | 用途 |
|---|---|
| `*.sharepoint.cn` | OneDrive 和团队文件库 |
| `login.partner.microsoftonline.cn`、`*.partner.microsoftonline.cn`、`*.microsoftonline.cn` | 登录 |
| `*.msauth.cn`、`*.msftauth.cn` 等 | 登录页面的资源 |
| `*.windowsazure.cn`、`*.chinacloudapi.cn` | 账号、安全信息等公共服务 |
| `*.partner.officewebapps.cn`、`公司名.officewebapps.cn` | 网页版 Word、Excel |
| `*.wns.windows.com` | 同步通知 |
| `partner.outlook.cn`、`*.partner.outlook.cn` | 邮件 |

完整、最新的清单（包括端口和 IP 地址）以微软官方文档为准：[URLs and IP address ranges for Microsoft 365 operated by 21Vianet](https://learn.microsoft.com/en-us/microsoft-365/enterprise/urls-and-ip-address-ranges-21vianet)。清单每月可能更新，交给 IT 时请附上这个链接（第 55 章 55.4 节）。

## C.4 本书引用的微软官方帮助

| 主题 | 链接 |
|---|---|
| 世纪互联版服务说明 | https://learn.microsoft.com/en-us/office365/servicedescriptions/office-365-platform-service-description/microsoft-365-operated-by-21vianet |
| OneDrive 图标的含义 | https://support.microsoft.com/zh-cn/office/11143026-8000-44f8-aaa9-67c985aa49b3 |
| 按需文件（文件随选） | https://support.microsoft.com/zh-cn/office/0e6860d3-d9f3-4971-b321-7092438fb38e |
| 还原已删除的文件 | https://support.microsoft.com/zh-cn/office/949ada80-0026-4db3-a953-c99083e6a84f |
| 还原你的 OneDrive（第 34 章） | https://support.microsoft.com/zh-cn/office/fa231298-759d-41cf-bcd0-25ac53eb8a15 |
| 更改 OneDrive 文件夹的位置 | https://support.microsoft.com/zh-cn/office/f386fb81-1461-40a7-be2c-712676b2c4ae |
| 重置 OneDrive | https://support.microsoft.com/zh-cn/office/34701e00-bf7b-42db-b960-84905399050c |
| OneDrive 和 SharePoint 中的限制 | https://support.microsoft.com/en-us/office/64883a5d-228e-48f5-b3d2-eb39e07630fa |
| OneDrive 错误代码的含义 | https://support.microsoft.com/en-us/onedrive/what-do-the-onedrive-error-codes-mean |
