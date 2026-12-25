#!/usr/bin/env python3
# 第 10 章示意图：确认电脑现状
from mk_ch10_13_ui import *

# 10-01 开始菜单里的 Office 应用
apps = [('i-word', 'Word', 'hl'), ('i-excel', 'Excel', 'hl'), ('i-ppt', 'PowerPoint', 'hl'), ('i-outlook', 'Outlook', 'hl'),
        ('i-teams', 'Microsoft Teams', 'hl-o'), ('i-od-blue', 'OneDrive', 'hl-o'),
        ('i-edge', 'Edge', ''), ('i-folder', '文件资源管理器', ''), ('i-gear', '设置', ''), ('i-file', '记事本', ''), ('i-img', '照片', ''), ('i-pc', '计算器', '')]
extra_css = '''<style>
.i-outlook{background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'%3E%3Crect x='1' y='1' width='14' height='14' rx='2' fill='%230f6cbd'/%3E%3Ctext x='8' y='12' font-size='10' font-family='Arial' font-weight='bold' fill='white' text-anchor='middle'%3EO%3C/text%3E%3C/svg%3E")}
.i-edge{background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'%3E%3Ccircle cx='8' cy='8' r='7' fill='%23179bd7'/%3E%3Cpath d='M3 9.5c1-3.5 6-4.5 9-2-1.5-.5-4 0-4.5 2s1.5 3.5 4.5 3c-2 2-7.5 1.8-9-3z' fill='%2340c070'/%3E%3C/svg%3E")}
.i-m365{background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'%3E%3Crect x='1' y='1' width='14' height='14' rx='4' fill='%23e8eefc'/%3E%3Cpath d='M4 11V5l4 3 4-3v6' fill='none' stroke='%235b5fc7' stroke-width='1.8'/%3E%3C/svg%3E")}
</style>'''
cells = ''.join(f'<div class="app {c}"><span class="ic {i}"></span>{t}</div>' for i, t, c in apps)
W('ch10-01-开始菜单里的Office应用', extra_css + f'''<div class="sm">
  <div class="sbox">搜索应用、设置和文档</div>
  <div class="hd"><span>已固定</span><span class="b">所有应用 ›</span></div>
  <div class="grid6">{cells}</div>
</div>''', note='红框：Office 的四个常用程序。橙框：Teams 和 OneDrive。已固定里没有的话，点右上角「所有应用」在字母列表里找。')

# 10-02 Word 的 文件 → 帐户 页
right = '''<h2>帐户</h2>
<div class="cols">
 <div class="col">
  <div class="lbl">用户信息</div>
  <div style="display:flex;gap:12px;align-items:center"><span class="av">张三</span><div><b>张三</b><div class="small">zhangsan@sample.com.cn</div></div></div>
  <div class="lnk">注销</div><div class="lnk">切换帐户</div>
  <div class="lbl">Office 主题</div><div style="border:1px solid #888;width:180px;padding:3px 8px">使用系统设置 <span style="font-size:10px">▼</span></div>
  <div class="lbl">已连接的服务</div>
  <div style="display:flex;gap:8px;align-items:center"><span class="ic i-od-blue"></span><div>OneDrive - 示例科技<div class="small">zhangsan@sample.com.cn</div></div></div>
 </div>
 <div class="col">
  <div class="lbl">产品信息</div>
  <div style="display:flex;gap:8px;align-items:center;margin-bottom:10px"><span class="ms-logo"><i></i><i></i><i></i><i></i></span><span style="font-size:18px">Microsoft 365</span></div>
  <div class="hl" style="padding:6px 8px;line-height:1.7"><b>订阅产品</b><br>Microsoft 365 企业应用版<br><span class="small">属于: zhangsan@sample.com.cn</span></div>
  <div class="small" style="margin:10px 0 6px">此产品包含</div>
  <div><span class="ic i-word"></span> <span class="ic i-excel"></span> <span class="ic i-ppt"></span> <span class="ic i-teams"></span></div>
  <div style="margin-top:14px"><span class="tile">管理帐户</span><span class="tile">更新选项</span><span class="tile hl-o">关于 Word</span></div>
 </div>
</div>'''
W('ch10-02-Word的帐户页', backstage(right), note='红框：「产品信息」下的订阅产品名称。橙框：「关于 Word」，点开看完整版本号。产品名称以你电脑上显示的为准。')

# 10-03 关于 Word 对话框
W('ch10-03-关于Word', '''<div class="dlg" style="width:560px">
<h4>关于 Microsoft® Word</h4>
<div class="hl" style="padding:4px 8px">Microsoft® Word 适用于 Microsoft 365 MSO (版本 2412 内部版本 16.0.18324.20168) 64 位</div>
<div style="margin-top:10px">产品 ID: 00000-00000-00000-AA000</div>
<div>会话 ID: ……</div>
<div class="small" style="margin-top:10px;line-height:1.6">……（下面是版权和许可条款，不用看）</div>
<div class="btns"><span class="btn p">确定</span></div>
</div>''', note='第一行能看到「Microsoft 365」字样和版本号。版本号每个月都会变，数字和图上不一样是正常的。')

# 10-04 任务栏右下角的云朵图标
W('ch10-04-任务栏的云朵图标', '''<div style="position:relative;width:640px;height:250px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px;overflow:hidden">
  <div class="abs" style="right:110px;bottom:56px;background:#f3f3f3;border:1px solid #ccc;border-radius:8px;box-shadow:0 6px 16px rgba(0,0,0,.18);padding:10px;display:grid;grid-template-columns:repeat(3,34px);gap:8px;justify-items:center">
    <span class="ic lg i-od-blue hl"></span><span class="ic i-gear"></span><span class="ic i-teams"></span>
  </div>
  <div class="abs" style="left:0;right:0;bottom:0">''' + taskbar('<span class="hl-o" style="padding:0 4px;font-weight:700">^</span><span>中</span><span class="ic i-pc"></span>') + '''</div>
  <div class="abs note" style="left:16px;top:16px;width:300px">① 先点任务栏右端的 <b>^</b>（显示隐藏的图标）<br>② 在弹出的小窗里找蓝色云朵</div>
</div>''', note='橙框：显示隐藏的图标。红框：蓝色云朵 = OneDrive 工作账号。白色云朵 = 个人账号，灰色云朵 = 还没登录。')

# 10-05 开始菜单搜索 OneDrive
W('ch10-05-开始菜单搜索OneDrive', extra_css + '''<div class="sm">
  <div class="sbox hl" style="color:#242424">OneDrive</div>
  <div class="res">
    <div class="best"><div class="small" style="margin-bottom:8px">最佳匹配</div>
      <div style="display:flex;gap:10px;align-items:center;background:#e8e8e8;border-radius:6px;padding:8px"><span class="ic lg i-od-blue"></span><div><b>OneDrive</b><div class="small">应用</div></div></div>
      <div class="small" style="margin:14px 0 6px">设置</div><div style="padding:4px 8px">OneDrive 设置</div>
    </div>
    <div class="rgt"><span class="ic xl i-od-blue"></span><b style="font-size:16px">OneDrive</b><div class="small">应用</div>
      <div style="width:100%;border-top:1px solid #eee;margin-top:6px;padding-top:8px"><div class="hl-o" style="padding:4px 8px">打开</div><div style="padding:4px 8px">以管理员身份运行</div><div style="padding:4px 8px">打开文件位置</div></div>
    </div>
  </div>
</div>''', note='红框：在开始菜单的搜索框里输入 OneDrive。能搜到名为「OneDrive」的应用，说明客户端装着；点橙框的「打开」启动它。')

# 10-06 设置 → 帐户 → 你的信息（Windows 用个人 Microsoft 帐户登录的样子）
content = '''<div class="blk" style="padding:18px 16px"><span class="av" style="width:64px;height:64px">张三</span><div class="t"><b style="font-size:16px">张三</b><br><div class="small hl" style="display:inline-block;padding:1px 6px;margin-top:6px">zhangsan1980@outlook.com</div><div class="small" style="margin-top:4px">管理员</div></div></div>
<div class="blk"><div class="t"><b>帐户设置</b></div></div>
<div class="blk hl-o"><div class="t">Microsoft 帐户</div><span style="color:#0067b8">改用本地帐户登录</span></div>
<div class="blk"><div class="t">调整你的照片</div></div>'''
W('ch10-06-Windows设置你的信息', settings('帐户', '帐户 › 你的信息', content, who='张三', mail='zhangsan1980@outlook.com'),
  note='这是 Windows 用<b>个人</b> Microsoft 帐户登录时的样子：红框是 outlook.com 之类的个人邮箱；橙框出现「改用本地帐户登录」。如果这里显示的是工作账号 zhangsan@sample.com.cn，或者显示「本地帐户」，就不是个人帐户。')

# 10-07 开始菜单里的「两个 Office」
W('ch10-07-开始菜单里的两个Office', extra_css + '''<div class="sm" style="width:600px">
  <div class="sbox" style="color:#242424">Office</div>
  <div style="background:#fff;border-radius:8px;padding:10px">
    <div class="small" style="margin-bottom:6px">应用</div>
    <div class="hl-b" style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-m365"></span><div><b>Microsoft 365 Copilot</b><div class="small">应用 · 以前叫「Office」「Microsoft 365」，是一个入口程序</div></div></div>
    <div style="display:flex;gap:10px;align-items:center;padding:8px;margin-top:6px" class="hl"><span class="ic lg i-word"></span><div><b>Word</b><div class="small">应用 · 真正的 Word 程序</div></div></div>
    <div style="display:flex;gap:10px;align-items:center;padding:8px;margin-top:6px" class="hl-o"><span class="ic lg i-word"></span><div><b>Word 2016</b><div class="small">应用 · 旧版本，应该由 IT 处理</div></div></div>
  </div>
</div>''', note='蓝虚线框：入口程序，不是 Office 本身，可以不管。红框：IT 装的 Microsoft 365 应用。橙框：如果同时还有带年份的旧版（例如 Word 2016），截图发给 IT。')
