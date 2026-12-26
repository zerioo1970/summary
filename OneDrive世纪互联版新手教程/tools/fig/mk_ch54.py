#!/usr/bin/env python3
# 第 54 章示意图：清除保存的账号和重装客户端
from mk_ch10_13_ui import W, settings, win

rows = [('OneDrive Cached Credential Business - zhangsan@sample.com.cn', True),
        ('MicrosoftOffice16_Data:orgid=zhangsan@sample.com.cn', True),
        ('OneDrive Cached Credential - zhangsan1980@outlook.com', False),
        ('virtualapp/didlogical', False)]
items = ''.join(f'''<div class="{'hl' if h else ''}" style="display:flex;justify-content:space-between;padding:7px 10px;border-bottom:1px solid #eee"><span>{n}</span><span style="color:#0067b8">修改时间：今天 ▼</span></div>''' for n, h in rows)
body = f'''<div style="padding:14px 18px;font-size:13px;background:#fff">
<div style="font-size:18px;margin-bottom:6px">管理你的凭据</div>
<div class="small muted" style="margin-bottom:10px">查看并删除你为网站、连接的应用程序和网络保存的登录信息。</div>
<div style="display:flex;gap:30px;margin-bottom:10px"><span>Web 凭据</span><span style="border-bottom:2px solid #0f6cbd;font-weight:600">Windows 凭据</span></div>
<div style="font-weight:600;margin:8px 0">普通凭据</div>{items}
<div class="hl-o" style="margin:10px 0 0 10px;display:inline-block;padding:2px 8px;color:#0067b8">展开某一项 → 删除</div></div>'''
W('ch54-01-凭据管理器', win('凭据管理器', body, width=760), note='控制面板 → 用户帐户 → 凭据管理器 → Windows 凭据。红框：带你工作账号的、名字里有 OneDrive 或 MicrosoftOffice 的项目。展开后点「删除」（橙框）。名称以实际为准，不认识的不要删。')

content = '''<div class="crumb">帐户 › 访问工作或学校帐户</div>
<div class="blk"><span class="ic lg i-sp"></span><div class="t"><b>工作或学校帐户</b><div class="small">zhangsan@sample.com.cn</div><div class="small">用于登录 Office、OneDrive 等工作应用</div></div><span class="btn hl">断开连接</span></div>
<div class="blk"><span class="ic lg i-sp"></span><div class="t"><b>已连接到 示例科技 的 Microsoft Entra ID</b><div class="small">由 示例科技 管理</div></div><span class="btn hl-o" style="color:#888">断开连接（不要点）</span></div>'''
W('ch54-02-访问工作或学校帐户', settings('帐户', '', content),
  note='设置 → 帐户 → 访问工作或学校帐户。红框：你自己登录 Office 时加上的账号，可以断开后重新加。橙框：写着「已连接到…Microsoft Entra ID」「由…管理」的，一般是 IT 把电脑加入公司时设的，<b>不要断开</b>，断开后可能登录不了电脑。显示文字以实际为准。')

content = '''<div class="crumb">应用 › 已安装的应用</div>
<div style="border:1px solid #ddd;border-radius:4px;padding:5px 10px;color:#333;background:#fff;margin-bottom:10px;width:300px">onedrive</div>
<div class="blk" style="position:relative"><span class="ic lg i-od-blue"></span><div class="t"><b>Microsoft OneDrive</b><div class="small">25.xxx · Microsoft Corporation</div></div><span class="hl" style="padding:0 6px">…</span>
<div class="menu abs" style="right:10px;top:46px;width:150px"><div class="mi">修改</div><div class="mi hl-o">卸载</div></div></div>
<div style="height:70px"></div>'''
W('ch54-03-卸载OneDrive', settings('应用', '', content),
  note='设置 → 应用 → 已安装的应用，搜索 onedrive，点「Microsoft OneDrive」右边的「…」（红框）→「卸载」（橙框）。公司电脑先问 IT。')
