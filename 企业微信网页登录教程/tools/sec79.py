B = '/projects/sandbox/summary/企业微信网页登录教程/'
P = open(B + 'code/ch07/WeComLogin/Program.cs', encoding='utf-8').read().split('\n')
H = open(B + 'code/ch07/WeComLogin/wwwroot/index.html', encoding='utf-8').read().split('\n')

def cs(a, b): return '```csharp\n' + '\n'.join(P[a-1:b]) + '\n```\n'
def js(a, b): return '```javascript\n' + '\n'.join(H[a-1:b]) + '\n```\n'

def item(title, what, where, code, log=None):
    s = f'**{title}**\n\n| 做什么 | 代码在哪 |\n|---|---|\n| {what} | {where} |\n\n'
    if code: s += code + '\n'
    if log: s += '网站控制台里对应的日志：`' + log + '`\n\n'
    return s

sec = '''### 7.9 19 步对应的代码

网站的代码到本章全部完成。下面按第 1 章 1.6 节的 1–19 步，一步一步列出它由哪段代码完成。代码片段是从 `code/ch07/WeComLogin` 里原样摘出来的，行号是这两个文件里的行号（第 10 章在 `index.html` 底部加备案号以后，`index.html` 的行号不变，因为页脚加在这些代码后面……见下方说明）。

对照着看的方法：左手第 1 章 1.6 节的图，右手本节，每一步找到对应的代码，再回到前面讲这段代码的那一章看细节。

'''
sec += item('第 1 步：员工点开应用，App 打开应用主页',
            '企业微信打开应用详情里填的"应用主页"网址', '不是代码，是企业微信管理后台的设置（第 11 章步骤 3）', None)
sec += item('第 2、8 步：你的服务器返回 index.html',
            '访问 `/` 时发 `wwwroot/index.html`', '`Program.cs` 第 36–38 行（第 3 章）', cs(35, 38))
sec += item('第 3 步：网页发现没有 code，向后台要授权链接',
            '读网址里的 code；没有就请求 `/api/auth-url`', '`index.html` 第 30 行、第 39–42 行（第 7 章 7.6 节）', js(30, 30) + '\n' + js(39, 42))
sec += item('第 4 步：后台拼好授权链接返回',
            '用配置里的 CorpID、AgentId、RedirectUri 拼出第 1 章 1.4.2 节格式的链接', '`Program.cs` 第 98–104 行；配置在第 17–22 行读出（第 7 章步骤 2）', cs(97, 104))
sec += item('第 5、6、7 步：跳到企业微信认人，302 跳回，浏览器自动打开',
            '网页只做一件事：让浏览器打开授权链接。认人、302、跟着跳转都由企业微信 App、企业微信服务器、浏览器完成', '`index.html` 第 43–44 行', js(43, 44))
sec += item('第 9 步：网页先把 code 从地址栏去掉',
            '地址栏换成 `/`，页面不重新加载，防止刷新时重复使用 code', '`index.html` 第 47–49 行（第 7 章 7.3 节）', js(47, 49))
sec += item('第 10 步：网页把 code 交给后台',
            '网页请求 `/api/me?code=`；后台收到后先检查有没有 code', '`index.html` 第 51 行；`Program.cs` 第 108–114 行（第 5 章）', js(51, 51) + '\n' + cs(108, 114), '1/5 收到 code：…')
sec += item('第 11、12 步：后台取 access_token',
            '带上 CorpID + Secret 调 `gettoken`，先看 errcode，再取 `access_token`', '`Program.cs` 第 116–125 行（第 4 章）', cs(116, 125), '2/5 取到 access_token')
sec += item('第 13、14 步：后台用 code 换 userid',
            '带上 access_token + code 调 `auth/getuserinfo`；没有 userid（外部人员）就拒绝', '`Program.cs` 第 127–145 行（第 5 章）', cs(127, 145), '3/5 code 换出 userid：zhangsan')
sec += item('第 15、16 步：读成员，拿到部门 ID',
            '带上 access_token + userid 调 `user/get`', '`Program.cs` 第 147–155 行（第 6 章）', cs(147, 155))
sec += item('第 17、18 步：逐个部门 ID 取部门名称',
            '每个部门 ID 调一次 `department/get`，名称用顿号连起来', '`Program.cs` 第 157–174 行（第 6 章）', cs(157, 174), '4/5 部门：销售部')
sec += item('查库（第 18、19 步之间）：按 userid 查员工表',
            '`WHERE LoginName = @LoginName`，参数值是 userid', '`Program.cs` 第 176–188 行（第 2、5 章）', cs(176, 188), '5/5 查到员工：zhangsan')
sec += item('第 19 步：返回 JSON，网页显示',
            '后台把姓名、手机号、部门作为 JSON 返回；网页用 `textContent` 填进页面', '`Program.cs` 第 190–196 行；`index.html` 第 64–70 行（第 3、7 章）', cs(190, 196) + '\n' + js(64, 70))
sec += '''汇总成一张表：

| 步骤 | 谁完成 | 文件和行号 | 日志 | 哪一章讲 |
|---|---|---|---|---|
| 1 | 企业微信 App | 管理后台的应用主页设置 | — | 第 11 章 |
| 2、8 | 你的后台 | `Program.cs` 36–38 | — | 第 3 章 |
| 3 | 网页 | `index.html` 30、39–42 | — | 第 7 章 |
| 4 | 你的后台 | `Program.cs` 98–104 | — | 第 7 章 |
| 5、6、7 | 网页发起，企业微信和浏览器完成 | `index.html` 43–44 | — | 第 1、7 章 |
| 9 | 网页 | `index.html` 47–49 | — | 第 7 章 |
| 10 | 网页 → 你的后台 | `index.html` 51；`Program.cs` 108–114 | `1/5 收到 code` | 第 5、7 章 |
| 11、12 | 你的后台 ↔ 企业微信 | `Program.cs` 116–125 | `2/5 取到 access_token` | 第 4 章 |
| 13、14 | 你的后台 ↔ 企业微信 | `Program.cs` 127–145 | `3/5 code 换出 userid` | 第 5 章 |
| 15、16 | 你的后台 ↔ 企业微信 | `Program.cs` 147–155 | — | 第 6 章 |
| 17、18 | 你的后台 ↔ 企业微信 | `Program.cs` 157–174 | `4/5 部门` | 第 6 章 |
| 查库 | 你的后台 ↔ SQL Server | `Program.cs` 176–188 | `5/5 查到员工` | 第 2、5 章 |
| 19 | 你的后台 → 网页 | `Program.cs` 190–196；`index.html` 64–70 | — | 第 3、7 章 |

第 11 章在手机上实测时，就按这张表的日志一列逐行核对。

'''
sec = sec.replace('（第 10 章在 `index.html` 底部加备案号以后，`index.html` 的行号不变，因为页脚加在这些代码后面……见下方说明）',
                  '（第 10 章在 `index.html` 里加备案号以后，`index.html` 的行号会往后移几行，代码本身不变）')
F = B + 'tools/tpl/第07章-页面接入授权流程.md'
s = open(F, encoding='utf-8').read()
i = s.index('---\n\n## 五、改坏一处试试')
s = s[:i] + sec + s[i:]
open(F, 'w', encoding='utf-8').write(s)
print('ok')
