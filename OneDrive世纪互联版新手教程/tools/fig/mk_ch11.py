#!/usr/bin/env python3
# 第 11 章示意图：工作电脑只用企业版，退出个人版 OneDrive
from mk_ch10_13_ui import *

# 11-01 任务栏里的两种云朵
W('ch11-01-白色云朵和蓝色云朵', '''<div style="position:relative;width:640px;height:270px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px;overflow:hidden">
  <div class="abs" style="right:96px;bottom:60px;background:#f3f3f3;border:1px solid #ccc;border-radius:8px;box-shadow:0 6px 16px rgba(0,0,0,.18);padding:10px 14px;display:flex;gap:18px;align-items:center">
    <span class="ic lg i-od-white hl"></span><span class="ic lg i-od-blue hl-o"></span><span class="ic i-teams"></span>
  </div>
  <div class="abs" style="left:24px;top:22px;background:#fff;border:1px solid #bbb;border-radius:4px;padding:6px 10px;font-size:12px;box-shadow:0 2px 6px rgba(0,0,0,.15)"><b>OneDrive - Personal</b><br>已是最新</div>
  <div class="abs" style="left:24px;top:84px;font-size:12px" class="small">↑ 鼠标停在<b style="color:#e0301e">白色</b>云朵上</div>
  <div class="abs" style="left:250px;top:22px;background:#fff;border:1px solid #bbb;border-radius:4px;padding:6px 10px;font-size:12px;box-shadow:0 2px 6px rgba(0,0,0,.15)"><b>OneDrive - 示例科技</b><br>已是最新</div>
  <div class="abs" style="left:250px;top:84px;font-size:12px">↑ 鼠标停在<b style="color:#f08c00">蓝色</b>云朵上</div>
  <div class="abs" style="left:0;right:0;bottom:0">''' + taskbar('<span style="font-weight:700">^</span><span>中</span>') + '''</div>
</div>''', note='红框：白色云朵 = 个人版（个人 Microsoft 账号）。橙框：蓝色云朵 = 企业版（工作账号）。鼠标停在云朵上，会显示账号对应的名称。')

# 11-02 资源管理器里的 OneDrive - Personal
tree = [node('i-folder', '主文件夹'), node('i-od-white', 'OneDrive - Personal', 'on hl'),
        node('i-folder', '桌面', 'l1'), node('i-folder', '文档', 'l1'), node('i-folder', '图片', 'l1'),
        node('i-pc', '此电脑'), node('i-folder', '桌面', 'l1'), node('i-folder', '文档', 'l1')]
rows = ['<tr><th>名称</th><th>状态</th><th>修改日期</th><th>类型</th></tr>',
        '<tr><td><span class="ic i-folder"></span> 桌面</td><td><span class="ic i-st-ok"></span></td><td>2026/12/21 9:12</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-folder"></span> 文档</td><td><span class="ic i-st-ok"></span></td><td>2026/12/21 9:12</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-folder"></span> 图片</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/20 18:40</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-folder"></span> 家庭照片</td><td><span class="ic i-st-cloud"></span></td><td>2026/10/02 20:15</td><td>文件夹</td></tr>']
W('ch11-02-资源管理器里的OneDrive-Personal', explorer('OneDrive - Personal', '› OneDrive - Personal', tree, rows, status='4 个项目')
  + '<div class="note" style="margin-top:10px">地址：<b>C:\\Users\\zhangsan\\OneDrive</b>。里面出现「桌面」「文档」「图片」，说明个人版很可能在备份这三个文件夹（11.4 节）。</div>',
  note='红框：左侧带白色云朵的「OneDrive - Personal」就是个人版的同步文件夹。')

# 11-03 个人版 OneDrive 设置 → 同步和备份
content = '''<h3>同步和备份</h3>
<div class="card" style="display:flex;align-items:center;gap:14px"><div style="flex:1"><b>备份重要的电脑文件夹</b><div class="small">桌面、文档、图片等文件夹会备份到 OneDrive</div></div><span class="btn hl">管理备份</span></div>
<div class="card" style="margin-top:12px;display:flex;justify-content:space-between"><span>在我登录到 Windows 时启动 OneDrive</span>''' + toggle(True) + '''</div>
<div class="card" style="margin-top:12px;color:#555">高级设置 ▼</div>'''
W('ch11-03-个人版的同步和备份', odset('同步和备份', content, title='OneDrive 设置 - Personal', icon='i-od-white'),
  note='从<b>白色</b>云朵打开的设置窗口，管的是个人版。红框：「管理备份」。')

# 11-04 管理备份：三个开关
rowsb = ''
for n, st in [('桌面', '已备份'), ('文档', '已备份'), ('图片', '已备份'), ('音乐', '未备份'), ('视频', '未备份')]:
    on = st == '已备份'
    hl = ' hl' if on else ''
    rowsb += f'<div style="display:flex;align-items:center;gap:12px;padding:9px 6px;border-bottom:1px solid #eee"><span class="ic i-folder"></span><div style="flex:1"><b>{n}</b><div class="small">{st}</div></div><span class="{hl.strip()}" style="padding:2px">{toggle(on)}</span></div>'
W('ch11-04-管理备份的开关', f'''<div class="dlg" style="width:520px">
<h4><span class="ic i-od-white"></span> 备份此电脑上的文件夹</h4>
<div class="small" style="margin-bottom:8px">zhangsan1980@outlook.com</div>
{rowsb}
<div class="btns"><span class="btn">关闭</span></div>
</div>''', note='开关是蓝色、下面写「已备份」的文件夹（红框），正在被个人版备份。图里的样子是"桌面、文档、图片都被个人版备份了"。')

# 11-05 停止备份时的两个选择
W('ch11-05-停止备份的两个选择', '''<div class="dlg" style="width:560px">
<h4>停止备份「桌面」?</h4>
<div style="margin-bottom:10px">选择停止备份后，文件保留在哪里：</div>
<div class="card hl" style="margin-bottom:10px"><b>● 仅保留在我的电脑上</b><div class="small">文件回到 C:\\Users\\zhangsan\\Desktop，从个人版 OneDrive 中删除</div></div>
<div class="card hl-o"><b>○ 仅保留在 OneDrive 中</b><div class="small">文件留在个人版 OneDrive，从这台电脑的桌面上移走</div></div>
<div class="btns"><span class="btn">取消</span><span class="btn p">停止备份</span></div>
</div>''', note='红框：文件回到电脑本机，个人版云上的这一份会被删除。橙框：文件留在个人版云上，本机桌面会变空。拿不准就选橙框，文件不会丢。按钮和文字以你电脑上显示的为准。')

# 11-06 帐户页：取消链接此电脑
content = '''<h3>帐户</h3>
<div class="card hl-b" style="display:flex;align-items:center;gap:14px">
  <span class="av p">张三</span>
  <div style="flex:1"><b>张三</b><div class="small">zhangsan1980@outlook.com</div><div class="small">OneDrive - Personal · 已使用 3.1 GB，共 5 GB</div></div>
  <span class="btn hl">取消链接此电脑</span>
</div>
<div class="card" style="margin-top:12px;display:flex;justify-content:space-between;align-items:center"><span>选择要在此设备上显示的文件夹</span><span class="btn">选择文件夹</span></div>
<div style="margin-top:12px;color:#0f6cbd">+ 添加帐户</div>'''
W('ch11-06-取消链接此电脑', odset('帐户', content, title='OneDrive 设置 - Personal', icon='i-od-white'),
  note='蓝虚线框：先确认这里是<b>个人</b>邮箱（outlook.com 等），不是 zhangsan@sample.com.cn。红框：「取消链接此电脑」。')

# 11-07 取消链接确认
W('ch11-07-取消链接帐户确认', '''<div class="dlg" style="width:500px">
<h4><span class="ic i-od-white"></span> 取消链接此电脑上的帐户?</h4>
<div>OneDrive 将停止在这台电脑上同步 zhangsan1980@outlook.com 的文件。云上的文件不会被删除，仍可在 OneDrive 网页上查看。</div>
<div class="small" style="margin-top:8px">已经下载到电脑上的文件会留在 C:\\Users\\zhangsan\\OneDrive；仅联机可用的文件将无法打开。</div>
<div class="btns"><span class="btn">取消</span><span class="btn p hl">取消链接帐户</span></div>
</div>''', note='红框：「取消链接帐户」。对话框里的说明文字是示意，以你电脑上显示的为准。')

# 11-08 桌面属性 → 位置
W('ch11-08-桌面属性的位置', '''<div class="win" style="width:460px">
  <div class="tb"><div class="t">桌面 属性</div><div class="ctl"><span>×</span></div></div>
  <div style="padding:10px 16px 16px;font-size:13px">
   <div style="display:flex;gap:2px;border-bottom:1px solid #ccc;margin-bottom:14px"><span style="padding:4px 10px">常规</span><span style="padding:4px 10px">共享</span><span style="padding:4px 10px">安全</span><span style="padding:4px 10px;border:1px solid #ccc;border-bottom:1px solid #fff;margin-bottom:-1px;background:#fff" class="hl-o">位置</span><span style="padding:4px 10px">以前的版本</span></div>
   <div style="line-height:1.7">"桌面"文件夹中的文件存储在下面的目标位置中。</div>
   <div class="hl" style="border:1px solid #888;padding:4px 8px;margin:10px 0">C:\\Users\\zhangsan\\Desktop</div>
   <div style="display:flex;gap:8px"><span class="btn">还原默认值</span><span class="btn">移动...</span><span class="btn">查找目标...</span></div>
   <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:18px"><span class="btn p">确定</span><span class="btn">取消</span><span class="btn">应用</span></div>
  </div></div>''', note='在资源管理器左侧「此电脑」下的「桌面」上右键 → 属性 → 位置（橙框）。红框是 C:\\Users\\zhangsan\\Desktop，说明桌面已经回到本机；如果是 C:\\Users\\zhangsan\\OneDrive\\桌面（或 Desktop），说明还在个人版里。')
