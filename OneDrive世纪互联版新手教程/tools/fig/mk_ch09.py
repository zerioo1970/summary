from odpage import *

def rb_rows(sel=()):
    data = [('i-word','旧合同.docx','12月23日 10:15','张三','我的文件/项目资料','56 KB'),
            ('i-folder','2025年周报','12月22日 16:40','张三','我的文件/周报','—'),
            ('i-excel','报价单-华东.xlsx','12月20日 09:02','李四','我的文件/报价','41 KB'),
            ('i-img','展会照片01.jpg','12月18日 14:30','张三','我的文件','2.3 MB')]
    out = []
    for i, r in enumerate(data):
        s = i in sel
        out.append(f'<tr class="{"sel" if s else ""}"><td style="width:26px;padding-right:0">{chk(s)}</td><td><div class="namecell"><span class="ic {r[0]}"></span>{r[1]}</div></td><td>{r[2]}</td><td>{r[3]}</td><td>{r[4]}</td><td>{r[5]}</td></tr>')
    return '\n'.join(out)
H = '<tr><th style="width:26px;padding-right:0"></th><th>名称</th><th>删除日期</th><th>删除者</th><th>原始位置</th><th>大小</th></tr>'

write('ch09-01-回收站', od('<span class="muted">清空回收站</span>', '回收站', H + rb_rows(), active='回收站', body_h=300).replace('<div class="it on">回收站</div>', '<div class="it on hl">回收站</div>'),
      note='左侧点「回收站」。「删除者」列能看出是谁删的，「原始位置」是还原后回到的地方。')

write('ch09-02-选中并还原', od('<span class="hl" style="padding:2px 8px;color:#0f6cbd">还原</span><span>删除</span><span class="muted">已选择 2 项</span>', '回收站', H + rb_rows(sel=(0, 2)), active='回收站', body_h=300),
      note='① 把鼠标移到文件上，点名字左边的圆圈选中（可以选多个）；② 点命令栏上的「还原」。')

bottom = '<tr><td colspan="6" style="padding:18px 10px;border:none"><span class="hl-o" style="padding:4px 8px">找不到要查找的内容? 请检查<span style="color:#0f6cbd">第二阶段回收站</span></span></td></tr>'
write('ch09-03-第二阶段回收站入口', od('<span class="muted">清空回收站</span>', '回收站', H + rb_rows() + bottom, active='回收站', body_h=330),
      note='回收站列表的最下方有一行链接。回收站里找不到时点它。')

H2 = H.replace('删除者', '删除者').replace('<th>原始位置</th>', '<th>原始位置</th>')
r2 = '''<tr><td style="width:26px;padding-right:0">%s</td><td><div class="namecell"><span class="ic i-pdf"></span>去年合同扫描件.pdf</div></td><td>10月09日 11:20</td><td>张三</td><td>我的文件/项目资料</td><td>3.1 MB</td></tr>
<tr><td style="width:26px;padding-right:0">%s</td><td><div class="namecell"><span class="ic i-excel"></span>客户报价(旧).xlsx</div></td><td>10月02日 15:48</td><td>张三</td><td>我的文件/报价</td><td>38 KB</td></tr>''' % (chk(True), chk(False))
p = od('<span class="hl" style="padding:2px 8px;color:#0f6cbd">还原</span><span>删除</span>', '第二阶段回收站', H2 + r2, active='回收站', body_h=240)
write('ch09-04-第二阶段回收站', p, note='这里是从回收站里再删掉（或清空回收站）的文件。操作方法和回收站一样：选中 → 还原。')

ctx = menu(['打开', '预览', '共享', '复制链接', '-', '下载', '删除', '移动到', '复制到', '重命名', '-', ('<span class="ic i-st-sync"></span>版本历史', 'on hl'), '详细信息'], 'left:300px;top:96px;width:200px')
write('ch09-05-右键版本历史', od('<span>打开</span><span>共享</span><span>复制链接</span><span>下载</span><span>删除</span>', '我的文件 › 报价',
      head(check=True) + rows(['报价单'], sel=('报价单',), check=True) + rows([('i-excel','报价单-华东.xlsx','12月20日','李四','41 KB','专用')], check=True), overlay=ctx, body_h=440),
      note='在文件上点右键（或点文件名右边的「…」），选「版本历史」。')

ver = '''<div class="dlg abs" style="right:20px;top:20px;width:470px;padding:16px 18px">
<h4>版本历史</h4><div class="small muted" style="margin-bottom:8px">报价单.xlsx</div>
<table class="grid" style="width:100%">
<tr><th>版本</th><th>修改时间</th><th>修改者</th><th>大小</th><th></th></tr>
<tr><td>8.0</td><td>今天 09:12</td><td>李四</td><td>35 KB</td><td>…</td></tr>
<tr><td>7.0</td><td>昨天 17:31</td><td>张三</td><td>34 KB</td><td>…</td></tr>
<tr style="background:#e1effa"><td>6.0</td><td>12月21日 15:05</td><td>张三</td><td>33 KB</td><td class="hl">…</td></tr>
<tr><td>5.0</td><td>12月21日 10:40</td><td>张三</td><td>33 KB</td><td>…</td></tr>
</table>
<div class="menu abs" style="right:-6px;top:238px;width:150px"><div class="mi">打开文件</div><div class="mi on hl-o">还原</div><div class="mi">删除</div></div>
</div>'''
write('ch09-06-版本历史列表', od('<span>打开</span><span>共享</span>', '我的文件 › 报价', head() + rows(['报价单']), overlay=ver, body_h=400),
      note='最上面一行是当前版本。选中要找回的版本，点它右边的「…」→「还原」；只想看看旧版本里写了什么，选「打开文件」。')

xl = '''<div class="win" style="width:820px">
 <div class="tb" style="background:#107c41;color:#fff"><div class="t"><span class="ic i-excel"></span>报价单.xlsx · 已保存到 OneDrive</div><div class="ctl"><span style="color:#fff">—</span><span style="color:#fff">□</span><span style="color:#fff">×</span></div></div>
 <div style="display:flex;min-height:300px">
  <div style="width:170px;background:#0e6b38;color:#fff;padding:12px 0">
   <div style="padding:8px 18px">← </div><div style="padding:8px 18px">开始</div><div style="padding:8px 18px">新建</div><div style="padding:8px 18px">打开</div>
   <div style="padding:8px 18px;background:#0a5a2f;font-weight:600" class="hl">信息</div><div style="padding:8px 18px">另存为</div></div>
  <div style="flex:1;padding:20px 26px">
   <div style="font-size:22px;margin-bottom:14px">信息</div>
   <div class="card" style="display:flex;gap:14px;align-items:center"><span class="ic xl i-st-sync"></span>
     <div><b>版本历史</b><div class="small">查看和还原以前的版本</div></div></div>
   <div class="card" style="margin-top:10px;display:flex;gap:14px;align-items:center"><span class="ic xl i-lockf"></span><div><b>保护工作簿</b><div class="small">控制其他人可以对此工作簿所做的更改类型</div></div></div>
  </div></div></div>'''
xl = xl.replace('<div class="card" style="display:flex;gap:14px;align-items:center"><span class="ic xl i-st-sync">', '<div class="card hl-o" style="display:flex;gap:14px;align-items:center"><span class="ic xl i-st-sync">')
write('ch09-07-Excel里的版本历史', xl, note='在电脑上用 Excel 打开 OneDrive 里的文件：文件 → 信息 → 版本历史。Word、PowerPoint 相同。')

cmp = '''<div class="row-flex" style="width:800px">
<div class="card" style="flex:1"><h5><span class="ic i-trash"></span> 电脑的回收站</h5><div class="small" style="line-height:1.8">· 在电脑上删除、<b>文件已下载在电脑上</b>的，会进这里<br>· 仅联机可用（蓝色云朵）的文件删除后<b>不进</b>这里<br>· 在网页上或别的电脑上删除的<b>不进</b>这里<br>· 从这里还原，OneDrive 会把文件重新同步到云上</div></div>
<div class="card blue" style="flex:1"><h5><span class="ic i-od-blue"></span> OneDrive 网页版回收站</h5><div class="small" style="line-height:1.8">· 不管在哪里删除，<b>都会进这里</b><br>· 保留 93 天（公司可能调整）<br>· 能看到是谁删的、原来在哪里<br>· <b>找回文件优先来这里</b></div></div>
</div>'''
write('ch09-08-两个回收站', cmp, ui=False)
