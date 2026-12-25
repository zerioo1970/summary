#!/usr/bin/env python3
# 第 23 章示意图：共享文件给同事
from mk import write, browser
from share_ui import od_page, share_dialog, chip, mail

ROWS = [('i-folder', '报价', ['12月20日', '张三', '专用'], False),
        ('i-excel', '报价单.xlsx', ['12月22日', '张三', '专用'], True),
        ('i-word', '产品介绍.docx', ['12月18日', '张三', '专用'], False)]

# 1 原理图：共享和发附件
write('ch23-01-共享和发附件的区别', '''<div class="row-flex" style="width:900px">
 <div class="card blue" style="flex:1">
  <h5>共享（发链接）</h5>
  <div class="center" style="margin:10px 0"><span class="ic i-cloud-big xl"></span><div><span class="ic i-excel"></span> 报价单.xlsx（只有一份）</div></div>
  <div class="row-flex" style="justify-content:center;gap:30px">
   <div class="center"><span class="ic i-person lg"></span><div>张三（所有者）</div></div>
   <div class="center"><span class="ic i-person lg"></span><div>李四（可以编辑）</div></div>
  </div>
  <div class="small" style="margin-top:10px;line-height:1.7">两个人打开的是云上同一个文件。张三改了，李四刷新就看到；张三随时可以收回权限。</div>
 </div>
 <div class="card orange" style="flex:1">
  <h5>发附件</h5>
  <div class="row-flex" style="justify-content:center;gap:30px;margin:10px 0">
   <div class="center"><span class="ic i-excel lg"></span><div>张三的一份</div></div>
   <div class="arrow-r">→</div>
   <div class="center"><span class="ic i-excel lg"></span><div>李四邮箱里的一份</div></div>
  </div>
  <div class="small" style="margin-top:22px;line-height:1.7">邮件发出去就是两个独立的文件。张三之后再改，李四手里的还是旧的；发出去的也收不回来。</div>
 </div>
</div>''', ui=False)

# 2 选中文件，点共享
write('ch23-02-选中文件点共享', od_page(ROWS,
    cmd='<span class="hl">共享</span><span>复制链接</span><span>下载</span><span>删除</span><span>重命名</span><span>…</span>'),
    note='在「我的文件」里点文件名左边的圆圈选中「报价单.xlsx」，命令栏变成针对这个文件的按钮，点红框里的「共享」。')

# 3 输入同事名字
sugg = '''<div class="menu" style="position:absolute;left:22px;top:96px;width:330px;z-index:6">
 <div class="mi on"><span class="ic i-person"></span><div>李四<div class="small">lisi@sample.com.cn</div></div></div>
 <div class="mi"><span class="ic i-person"></span><div>李小明<div class="small">lixiaoming@sample.com.cn</div></div></div>
</div>'''
write('ch23-03-输入同事名字', '<div style="position:relative">' +
      share_dialog('报价单.xlsx', to_html='李', hl_to='hl') + sugg + '</div>',
      note='输入名字的一两个字，下面会弹出公司通讯录里的同事。看清邮箱再点，同名同姓的人很常见。')

# 4 选权限
perm_menu = '''<div class="menu" style="position:absolute;right:20px;top:96px;width:170px;z-index:6">
 <div class="mi on"><b>可以编辑</b><span class="k">✓</span></div>
 <div class="mi">可以查看</div>
</div>'''
write('ch23-04-选择可以编辑或可以查看', '<div style="position:relative">' +
      share_dialog('报价单.xlsx', to_html=chip('李四'), hl_perm='hl', msg='李四：报价单请帮忙核对一下第 3 行的单价。',
                   hl_send='hl-o') + perm_menu + '</div>',
      note='红框：点名字框右边的权限按钮，选「可以编辑」或「可以查看」。橙框：写好留言后点「发送」。')

# 5 资源管理器右键
write('ch23-05-资源管理器右键共享', '''<div style="position:relative;width:860px;height:420px">
<div class="win ex"><div class="tb"><div class="t"><span class="ic i-od-blue"></span>OneDrive - 示例科技</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
 <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">› OneDrive - 示例科技</div><div class="srch">搜索 OneDrive - 示例科技</div></div>
 <div class="main" style="min-height:330px"><div class="tree"><div class="n on"><span class="ic i-od-blue"></span>OneDrive - 示例科技</div><div class="n l1"><span class="ic i-folder"></span>报价</div><div class="n"><span class="ic i-pc"></span>此电脑</div></div>
 <div class="list"><table><tr><th>名称</th><th>状态</th><th>修改日期</th></tr>
  <tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td></tr>
  <tr class="sel"><td><span class="ic i-excel"></span> 报价单.xlsx</td><td><span class="ic i-st-ok"></span></td><td>2026/12/22 10:12</td></tr>
  <tr><td><span class="ic i-word"></span> 产品介绍.docx</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/18 15:40</td></tr>
 </table></div></div></div>
<div class="menu abs" style="left:330px;top:120px;width:280px">
 <div class="mi">打开</div><div class="mi">打开方式</div>
 <div class="sep"></div>
 <div class="mi hl"><span class="ic i-od-blue"></span>共享</div>
 <div class="mi"><span class="ic i-od-blue"></span>OneDrive<span class="k">›</span></div>
 <div class="sep"></div>
 <div class="mi">复制文件地址</div><div class="mi">属性<span class="k">Alt+Enter</span></div>
 <div class="sep"></div>
 <div class="mi">显示更多选项</div>
</div></div>''', note='选带蓝色云朵的「共享」（OneDrive 的共享），不要选 Windows 自带的共享图标（那是发给附近设备或发邮件附件）。')

# 6 同事收到的邮件
write('ch23-06-同事收到的共享邮件', mail('张三 与你共享了“报价单.xlsx”', '''
 <div style="font-size:15px;margin-bottom:10px"><b>张三</b> 与你共享了一个文件</div>
 <div style="background:#f5f5f5;border-left:3px solid #0f6cbd;padding:8px 12px;margin-bottom:12px">李四：报价单请帮忙核对一下第 3 行的单价。</div>
 <div class="hl" style="display:inline-flex;align-items:center;gap:10px;border:1px solid #ddd;border-radius:6px;padding:10px 14px"><span class="ic i-excel lg"></span><b>报价单.xlsx</b></div>
 <div style="margin-top:14px"><span class="btn p hl-o">打开</span></div>
 <div class="small" style="margin-top:14px">此链接仅适用于直接收件人。</div>'''),
 note='邮件里的文字以实际收到的为准。红框是文件名，橙框是「打开」按钮，点哪个都行。')

# 7 打开后
grid = ''.join(f'<tr><td style="background:#f3f3f3">{i}</td>' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>'
               for i, r in enumerate([['产品', '数量', '单价'], ['A 型', '10', '1,200'], ['B 型', '5', '2,600'], ['C 型', '8', '980']], 1))
excel = f'''<div style="font-size:13px">
 <div style="height:44px;background:#107c41;color:#fff;display:flex;align-items:center;gap:14px;padding:0 14px">
  <span class="waffle" style="width:18px;height:18px;background-image:radial-gradient(#fff 1.6px,transparent 1.8px);background-size:6px 6px"></span><b>Excel</b><span>报价单.xlsx</span>
  <span style="margin-left:auto" class="hl-b">张三 · 李四</span></div>
 <div style="display:flex;gap:18px;padding:8px 14px;border-bottom:1px solid #e1e1e1"><span>文件</span><b>开始</b><span>插入</span><span>数据</span><span>审阅</span><span>视图</span>
  <span style="margin-left:auto" class="hl">编辑 ▼</span><span class="btn p" style="padding:2px 12px">共享</span></div>
 <table style="border-collapse:collapse;margin:0" class="grid"><tr><th></th><th>A</th><th>B</th><th>C</th></tr>{grid}</table>
</div>'''
write('ch23-07-同事打开后看到的样子', browser('https://sample-my.sharepoint.cn/:x:/g/personal/zhangsan_sample_com_cn/...',
      '报价单.xlsx', excel, width=760),
      note='李四在浏览器里打开的是张三 OneDrive 里的文件。红框：有编辑权限时显示「编辑」，只有查看权限时显示「查看」。蓝框：正在看这个文件的人。')
