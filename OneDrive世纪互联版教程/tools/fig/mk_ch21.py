from mk_odset import *

TASK = '<div class="taskbar abs" style="left:0;right:0;bottom:0;border-radius:0 0 8px 8px"><div class="tray"><span>∧</span>{icon}<span>中</span></div><div class="clock">10:30<br>2026/12/22</div></div>'

# 21-01 方法二：右键云朵
write('ch21-01-右键云朵打开设置', f'''<div style="position:relative;width:560px;height:330px;background:#f3f5f8;border-radius:8px">
  {gear_menu(hl='设置', style='left:300px;top:20px;width:200px')}
  <span class="badge abs" style="left:508px;top:24px">2</span>
  {TASK.format(icon='<span class="ic i-od-blue hl"></span><span class="badge" style="width:20px;height:20px;font-size:12px">1</span>')}
</div>''', note='① 在任务栏的蓝色云朵上点右键；② 在弹出的菜单里点「设置」。新版 OneDrive 右键时也可能直接打开和左键一样的弹出窗口，那就按方法一点齿轮。')

# 21-02 暂停同步子菜单
sub = '''<div class="menu abs" style="left:432px;top:56px;width:150px"><div class="mi hl">2 小时</div><div class="mi">8 小时</div><div class="mi">24 小时</div></div>'''
write('ch21-02-暂停同步菜单', f'''<div style="position:relative;width:640px;height:420px;background:#f3f5f8;border-radius:8px">
  <div class="abs" style="left:20px;top:20px">{flyout(gear_hl='hl')}</div>
  {gear_menu(hl='暂停同步', style='left:230px;top:20px;width:200px', sub=sub)}
  <span class="badge abs" style="left:590px;top:62px">3</span>
  {TASK.format(icon='<span class="ic i-od-blue"></span>')}
</div>''', note='点云朵 → 齿轮 → 「暂停同步」→ 选 2 小时、8 小时或 24 小时。')

# 21-03 已暂停
write('ch21-03-已暂停的提示', f'''<div style="position:relative;width:440px;height:380px;background:#f3f5f8;border-radius:8px;padding:20px">
{flyout(status='<b>同步已暂停</b><div class="small">将在 2 小时后自动恢复</div>', status_icon='i-warn', head_extra='<span class="hl-o" style="padding:2px 6px;margin-right:6px;color:#0f6cbd">▶ 恢复同步</span>', body_rows='<div class="row"><span class="ic i-excel"></span><div>报价单.xlsx<div class="sub">等待上传</div></div></div>')}
{TASK.format(icon='<span class="ic i-od-gray hl"></span>')}
</div>''', note='暂停后，任务栏云朵上出现暂停标记（红框），弹出窗口显示已暂停。点橙框里的恢复按钮或提示，马上恢复同步。按钮的位置和文字以你电脑上的界面为准。')

# 21-04 高级设置：上传下载速率
write('ch21-04-限制上传下载速度', settings('sync', '''<h3>同步和备份</h3>
<div class="sec">高级设置 <span style="font-size:10px">▲</span></div>
<div class="blk"><div class="tx"><b>文件协作</b><div class="sub">使用 Office 应用程序同步打开的 Office 文件</div></div><span class="tg"></span></div>
<div class="blk hl" style="display:block">
 <b>限制上传速率</b>
 <div style="line-height:2;margin-top:4px"><span class="rb"></span> 不限制　<span class="rb on"></span> 限制为 <span style="border:1px solid #888;padding:0 8px">500</span> KB/秒　<span class="rb"></span> 自动调整</div>
</div>
<div class="blk hl" style="display:block">
 <b>限制下载速率</b>
 <div style="line-height:2;margin-top:4px"><span class="rb"></span> 不限制　<span class="rb on"></span> 限制为 <span style="border:1px solid #888;padding:0 8px">2000</span> KB/秒</div>
</div>
<div class="blk"><div class="tx"><b>文件随选</b><div class="sub">节省空间，使用文件时再下载</div></div><span class="btn">释放磁盘空间</span></div>'''),
 note='可以填的数值是 50–100,000 KB/秒（微软帮助）。上传还可以选「自动调整」，只用空闲的带宽。新版界面可能是开关加输入框，作用一样。')

# 21-05 首选项
write('ch21-05-开机启动和自动暂停', settings('sync', '''<h3>同步和备份</h3>
<div class="blk"><span class="ic i-pc lg"></span><div class="tx"><b>将重要的电脑文件夹备份到 OneDrive</b></div><span class="btn">管理备份</span></div>
<div class="sec">首选项</div>
<div class="blk hl"><span class="badge" style="width:20px;height:20px;font-size:12px">1</span><div class="tx">在我登录到 Windows 时启动 OneDrive</div><span class="tg"></span></div>
<div class="blk hl-o"><span class="badge o" style="width:20px;height:20px;font-size:12px">2</span><div class="tx">设备处于按流量计费的网络时暂停同步</div><span class="tg"></span></div>
<div class="blk hl-o"><span class="badge o" style="width:20px;height:20px;font-size:12px">3</span><div class="tx">设备处于节电模式时暂停同步</div><span class="tg"></span></div>
<div class="sec">高级设置 <span style="font-size:10px">▼</span></div>'''))

# 21-06 通知选项卡
write('ch21-06-通知选项卡', settings('note', '''<h3>通知</h3>
<div class="blk"><div class="tx">当其他人与我共享或编辑我共享的文件时通知我</div><span class="tg"></span></div>
<div class="blk hl"><div class="tx">当云中删除了许多文件时通知我</div><span class="tg"></span></div>
<div class="blk hl"><div class="tx">在从云中删除我在此电脑上删除的许多文件之前通知我</div><span class="tg"></span></div>
<div class="blk"><div class="tx">当同步自动暂停时通知我</div><span class="tg"></span></div>
<div class="small" style="margin-top:12px">也可以在 Windows 设置 → 系统 → 通知 里管理 OneDrive 的通知</div>'''),
 note='红框是和"防止误删"有关的两项，建议保持打开（第 15 章 15.5 节、第 32 章 32.2 节）。选项的文字和数量随版本不同，以你电脑上的界面为准。')

# 21-07 被公司锁定的选项
write('ch21-07-被公司策略锁定的选项', settings('sync', '''<h3>同步和备份</h3>
<div class="blk hl"><span class="ic i-lockf"></span><div class="tx dis"><b>将重要的电脑文件夹备份到 OneDrive</b><div class="sub">此设置由你的组织管理</div></div><span class="btn dis" style="border-color:#ccc">管理备份</span></div>
<div class="sec">首选项</div>
<div class="blk"><div class="tx">在我登录到 Windows 时启动 OneDrive</div><span class="tg"></span></div>
<div class="blk hl"><span class="ic i-lockf"></span><div class="tx dis">设备处于按流量计费的网络时暂停同步</div><span class="tg dis off"></span></div>
<div class="sec">高级设置 <span style="font-size:10px">▲</span></div>
<div class="blk hl"><span class="ic i-lockf"></span><div class="tx dis"><b>限制上传速率</b><div class="sub">由你的 IT 部门设置</div></div></div>'''),
 note='被公司策略管理的选项是灰色的、点不动，或者整项不显示。提示文字以实际为准。这种情况不是电脑坏了，按公司规定执行。')
