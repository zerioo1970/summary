#!/usr/bin/env python3
# 第 14 章　在电脑上登录OneDrive世纪互联账号 的示意图
from mk_odc import *

# 14-01 开始菜单搜索 OneDrive
write('ch14-01-开始菜单搜索OneDrive', STYLE + '''<div class="win" style="width:640px">
  <div style="padding:16px 18px;background:#f3f3f3">
    <div style="background:#fff;border:1px solid #ccc;border-radius:18px;padding:7px 14px;color:#333" class="hl-o">OneDrive</div>
  </div>
  <div style="display:flex;min-height:230px">
    <div style="width:300px;padding:14px 16px;border-right:1px solid #eee">
      <div class="small" style="margin-bottom:8px">最佳匹配</div>
      <div class="hl" style="display:flex;gap:12px;align-items:center;background:#e8f1fb;border-radius:6px;padding:10px 12px">
        <span class="ic i-od-blue lg"></span><div><b>OneDrive</b><div class="small">应用</div></div></div>
      <div class="small" style="margin:16px 0 8px">设置</div>
      <div style="padding:6px 12px">OneDrive 设置（不是这个）</div>
    </div>
    <div style="flex:1;padding:24px;text-align:center">
      <span class="ic i-od-blue xl"></span>
      <div style="font-size:17px;font-weight:600;margin:6px 0 16px">OneDrive</div>
      <div style="text-align:left;line-height:2.2;padding-left:40px"><div class="hl-o" style="display:inline-block;padding:0 8px">打开</div><div style="padding-left:8px">以管理员身份运行</div><div style="padding-left:8px">打开文件位置</div></div>
    </div>
  </div>
</div>''', note='橙框：在开始菜单的搜索框输入 OneDrive。红框：选「最佳匹配」里类型为「应用」的 OneDrive，点「打开」。')

# 14-02 输入工作邮箱
write('ch14-02-输入工作邮箱', setup_win('''
<span class="ic i-od-blue xl"></span>
<h3>设置 OneDrive</h3>
<div class="p">将文件放入 OneDrive，以便从任意设备获取文件。</div>
<div class="in hl">zhangsan@sample.com.cn</div>
<div class="small" style="color:#0067b8">创建帐户</div>
<div class="bt"><span class="btn p hl-o">登录</span></div>'''),
      note='红框：输入 IT 发给你的工作邮箱（账号）。橙框：点「登录」。不要输入 @outlook.com、@qq.com 等私人邮箱。')

# 14-03 转到世纪互联登录页输入密码
write('ch14-03-输入密码', setup_win(login_card('''
<div class="small hl-o" style="margin-bottom:6px;display:inline-block">← zhangsan@sample.com.cn</div>
<h3>输入密码</h3>
<div class="input hl">••••••••</div>
<div class="link">忘记了密码?</div>
<div class="btns"><span class="btn p">登录</span></div>''').replace('padding: 40px 0', ''), width=600),
      note='登录框嵌在 OneDrive 窗口里，看不到网址。橙框：确认上面显示的是你的工作账号。红框：输入你在第 4 章改好的密码（不是初始密码）。之后如果要输入短信验证码，按第 4 章的方法输入。')

# 14-04 这是你的 OneDrive 文件夹
write('ch14-04-OneDrive文件夹位置', setup_win('''
<span class="ic i-folder xl"></span>
<h3>这是你的 OneDrive 文件夹</h3>
<div class="p">将文件添加到此处，以便你可以从其他设备访问这些文件，并且仍然在此电脑上保留它们。</div>
<div style="display:flex;justify-content:space-between;align-items:center;border:1px solid #ddd;border-radius:6px;padding:10px 14px;margin:16px 0;text-align:left">
 <div class="hl" style="padding:2px 4px">你的 OneDrive 文件夹位于 <b>C:\\Users\\zhangsan\\OneDrive - 示例科技</b></div>
 <span style="color:#0067b8;white-space:nowrap;margin-left:12px" class="hl-b">更改位置</span>
</div>
<div class="bt" style="justify-content:flex-end"><span class="btn p hl-o">下一步</span></div>''', width=640),
      note='红框：默认位置。一般不用改，直接点橙框里的「下一步」。蓝色虚线框：只有 IT 要求放到别的盘时才点「更改位置」（第 22 章）。')

# 14-05 备份文件夹页
write('ch14-05-备份文件夹页', setup_win('''
<h3>备份你的文件夹</h3>
<div class="p">即使电脑丢失，这些文件夹中的文件也会受到保护，可以在其他设备上访问。</div>
<div style="display:flex;justify-content:center;gap:14px;margin:18px 0" class="hl">
 <div class="card" style="width:120px"><span class="ic i-folder lg"></span><div>桌面</div><span class="sw"></span></div>
 <div class="card" style="width:120px"><span class="ic i-folder lg"></span><div>文档</div><span class="sw"></span></div>
 <div class="card" style="width:120px"><span class="ic i-folder lg"></span><div>图片</div><span class="sw"></span></div>
</div>
<div class="bt"><span class="btn hl-b">稍后</span><span class="btn p hl-o">开始备份</span></div>''', width=640),
      note='这一页只在公司打开了相应设置时才出现。公司要求备份：点橙框「开始备份」。公司没有要求或你不确定：点蓝色虚线框「稍后」，第 15 章 15.3 节再决定。')

# 14-06 了解 OneDrive 的几页说明和最后一页
write('ch14-06-向导最后一页', '''<div class="row-flex">''' + setup_win('''
<h3>了解 OneDrive</h3>
<div style="display:flex;justify-content:center;gap:12px;margin:12px 0">
 <span class="ic i-st-cloud lg"></span><span class="ic i-st-ok lg"></span><span class="ic i-st-pin lg"></span></div>
<div class="p" style="font-size:13px">文件随选：文件显示在列表里，<br>用到时才下载，节省空间。</div>
<div class="small" style="margin-top:8px">● ○ ○</div>
<div class="bt"><span class="btn p hl-o">下一步</span></div>''', width=360) + setup_win('''
<span class="ic i-od-blue xl"></span>
<h3>你的 OneDrive 已准备就绪</h3>
<div class="p" style="font-size:13px">文件正在后台同步。</div>
<div class="bt"><span class="btn p hl">打开我的 OneDrive 文件夹</span></div>''', width=360) + '</div>',
      note='左：向导中间的说明页，介绍按需文件（文件随选）等，看完点「下一步」。右：最后一页，点红框按钮打开文件夹。每页的标题和文字以你电脑上显示的为准。')

# 14-07 资源管理器里的 OneDrive - 示例科技
write('ch14-07-资源管理器里出现OneDrive', explorer('› OneDrive - 示例科技', [
    ('<span class="ic i-folder"></span>主文件夹', ''),
    ('<span class="ic i-od-blue"></span>OneDrive - 示例科技', 'on hl'),
    ('<span class="ic i-pc"></span>此电脑', ''),
    ('<span class="ic i-folder"></span>本地磁盘 (C:)', 'l1'),
], [
    ['<span class="ic i-folder"></span> 报价', '<span class="ic i-st-cloud"></span>', '2026/12/20 9:30', '文件夹', ''],
    ['<span class="ic i-folder"></span> 周报', '<span class="ic i-st-cloud"></span>', '2026/12/19 17:05', '文件夹', ''],
    ['<span class="ic i-excel"></span> 2026年客户名单.xlsx', '<span class="ic i-st-cloud"></span>', '2026/12/22 10:12', 'Microsoft Excel 工作表', '86 KB'],
    ['<span class="ic i-word"></span> 产品介绍.docx', '<span class="ic i-st-cloud"></span>', '2026/12/18 15:40', 'Microsoft Word 文档', '1.2 MB'],
], title='OneDrive - 示例科技', col_hl=(1, 'hl-o'),
    extra='<div class="abs note" style="left:40px;top:180px;width:420px">刚登录完，文件大多显示蓝色云朵（仅联机可用），这是正常的：文件在云上，用的时候才下载（第 17 章）。</div>',
    height=280), note='红框：左侧导航里带蓝色云朵的「OneDrive - 示例科技」。橙框：「状态」列。')

# 14-08 Windows 设置 → 帐户 → 访问工作或学校
write('ch14-08-访问工作或学校', STYLE + '''<div class="win" style="width:780px">
  <div class="tb"><div class="t">设置</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div style="display:flex;min-height:330px">
    <div class="navl" style="width:180px"><div class="it">系统</div><div class="it">蓝牙和其他设备</div><div class="it">网络和 Internet</div><div class="it">应用</div><div class="it on">帐户</div><div class="it">时间和语言</div></div>
    <div style="flex:1;padding:16px 22px">
      <div style="font-size:20px;font-weight:600;margin-bottom:14px">帐户 › 访问工作或学校</div>
      <div class="set-row"><div class="tx">添加工作或学校帐户</div><span class="btn">连接</span></div>
      <div class="set-row hl" style="margin-top:10px"><span class="ic i-person lg"></span><div class="tx"><b>工作或学校帐户</b><div class="sub">zhangsan@sample.com.cn</div></div><span class="small">▼</span></div>
      <div style="margin:4px 0 0 54px;display:flex;gap:10px"><span class="btn hl-o">信息</span><span class="btn">断开连接</span></div>
      <div class="note" style="margin-top:16px">这一项是 Office、OneDrive、Teams 登录工作账号时 Windows 自动加上的，<b>不要点「断开连接」</b>。<br>这里显示的文字（例如「已连接到 示例科技 的 Azure AD」）随 Windows 版本和公司设置不同。</div>
    </div>
  </div>
</div>''', note='红框：你的工作账号。在这里点「断开连接」会让 Office、OneDrive 等一起退出工作账号，除非 IT 让你操作，否则不要点。')

# 14-09 文件夹已存在
write('ch14-09-文件夹已存在', setup_win('''
<span class="ic i-warn xl"></span>
<h3>此文件夹已包含文件</h3>
<div class="p" style="text-align:left">位置 C:\\Users\\zhangsan\\OneDrive - 示例科技 中已有文件。<br>如果这些文件和 OneDrive 中的文件相同，将会合并成一组文件。</div>
<div class="bt"><span class="btn hl-o">选择新文件夹</span><span class="btn p hl">使用此文件夹</span></div>''', width=600),
      note='红框「使用此文件夹」：这个文件夹就是你以前在这台电脑上同步过的 OneDrive 文件夹（重新登录时最常见）。橙框「选择新文件夹」：想换一个位置。提示的具体文字以电脑上显示的为准。')
