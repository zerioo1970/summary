#!/usr/bin/env python3
# 第 52 章示意图：同步卡住和单个文件不同步
from mk_odset import write, explorer, n as tn

def fly(status, rows, h=300):
    return f'''<div style="position:relative;width:440px;height:{h}px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 {status}{rows}</div></div>'''

write('ch52-01-一直正在处理更改', fly('<div class="status hl"><span class="ic lg i-st-sync"></span><div><b>正在处理 1,245 个更改</b><div class="small">正在检查文件……</div></div></div>',
      '<div class="row small muted">最近活动</div><div class="row"><span class="ic i-folder"></span><div>华东项目<div class="sub">正在处理 · 3 小时前</div></div></div>', 240),
      note='红框：数字长时间不变，就是卡住了。数字在变（变少或变多）说明还在工作，再等等。文字以实际为准。')

write('ch52-02-没有权限上传', fly('<div class="status"><span class="ic lg i-st-err"></span><div><b>有 1 个项目无法同步</b></div></div>',
      '''<div class="row hl"><span class="ic i-st-err"></span><div>报价单-华东-张三改.xlsx<div class="sub" style="color:#c50f1f">你没有权限将此文件上传到“华东项目”。</div></div></div>
<div style="padding:4px 14px 12px;display:flex;gap:8px;justify-content:flex-end"><span class="btn">查看详细信息</span></div>''', 280),
      note='在别人共享给你「可以查看」的文件夹里新建、修改了文件，传不上去（红框）。处理见 52.5 节。提示文字以实际为准。')

tree = tn('OneDrive - 示例科技', 'i-od-blue', 0) + '<div class="n l1 on"><span class="ic i-folder"></span> 华东项目</div>'
rows = '''<tr><td><span class="ic i-excel"></span> 报价单-华东.xlsx</td><td><span class="ic i-st-cloud"></span> <span class="ic i-st-lock"></span></td><td>2026/12/20 9:02</td><td>Excel 工作表</td></tr>
<tr class="sel"><td><span class="ic i-excel"></span> 报价单-华东-张三改.xlsx</td><td class="hl"><span class="ic i-st-err"></span></td><td>2026/12/29 10:14</td><td>Excel 工作表</td></tr>'''
write('ch52-03-只读文件夹里的锁形图标', explorer('华东项目', '› OneDrive - 示例科技 › 华东项目', tree, rows, status='2 个项目'),
      note='只能查看的共享文件夹里，原有的文件旁边可能带一个小锁（表示不能修改，是否显示以实际为准）。你新放进去的文件是红叉（红框），因为没有权限上传。')

write('ch52-04-文件正被使用', fly('<div class="status"><span class="ic lg i-st-err"></span><div><b>有 1 个项目无法同步</b></div></div>',
      '<div class="row hl"><span class="ic i-st-err"></span><div>客户数据库.accdb<div class="sub" style="color:#c50f1f">文件已打开或正被另一个程序使用，无法同步。</div></div></div>', 220),
      note='文件被某个程序一直开着，OneDrive 就传不上去。关闭那个程序后再看。数据库这类一直开着的文件不适合放 OneDrive（第 1 章 1.6 节）。')
