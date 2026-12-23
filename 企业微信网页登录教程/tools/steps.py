"""19 步三方时序图生成器：hl 里的步骤用橙色底框出"""
LINES = [
    ('seg', 'Note over P,W: 第一段：认人，拿到 code'),
    (1, 'P->>S: 点开应用，打开应用主页 https://hr.abc.com/'),
    (2, 'S-->>P: 返回网页 index.html'),
    (3, 'P->>S: 网页发现没有 code，请求 /api/auth-url'),
    (4, 'S-->>P: 返回授权链接 open.weixin.qq.com/...'),
    (5, 'P->>W: 打开授权链接，App 同时带上登录身份'),
    ('w1', 'Note over W: 认出员工<br/>生成 code'),
    (6, 'W-->>P: 跳转：请去 https://hr.abc.com/?code=CODE&state=wecom'),
    (7, 'P->>S: 浏览器自动打开带 code 的网址'),
    (8, 'S-->>P: 再次返回 index.html'),
    ('seg', 'Note over P,W: 第二段：后台用 code 换出身份'),
    (9, 'P->>P: 网页先把 code 从地址栏去掉'),
    (10, 'P->>S: 请求 /api/me?code=CODE'),
    (11, 'S->>W: gettoken：CorpID + Secret'),
    (12, 'W-->>S: access_token'),
    (13, 'S->>W: auth/getuserinfo：access_token + code'),
    (14, 'W-->>S: userid = zhangsan'),
    ('seg', 'Note over P,W: 第三段：查部门、查数据库，返回结果'),
    (15, 'S->>W: user/get：access_token + userid'),
    (16, 'W-->>S: department = [2]（部门 ID）'),
    (17, 'S->>W: department/get：access_token + 部门 ID'),
    (18, 'W-->>S: name = 销售部'),
    ('db', 'Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号'),
    (19, 'S-->>P: JSON：登录名、姓名、手机号、部门'),
    ('show', 'Note over P: 网页显示员工信息'),
]
HEAD = '''```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
'''


def diagram(hl):
    out = [HEAD]
    inrect = False
    for key, line in LINES:
        on = key in hl
        if on and not inrect:
            out.append('    rect rgb(255, 224, 178)\n'); inrect = True
        if not on and inrect:
            out.append('    end\n'); inrect = False
        out.append(('        ' if inrect else '    ') + line + '\n')
    if inrect:
        out.append('    end\n')
    out.append('```\n')
    return ''.join(out)
