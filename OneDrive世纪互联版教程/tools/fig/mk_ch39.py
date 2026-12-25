#!/usr/bin/env python3
# 第 39 章示意图：取消同步某个共享文件夹或团队文件库
from mk_odset import write, settings, explorer, n as tn
from share_ui import od_page
from odpage import menu

SC = '<span style="position:relative;display:inline-block"><span class="ic i-folder"></span><span style="position:absolute;left:-2px;bottom:-3px;font-size:10px;background:#fff;border:1px solid #888;border-radius:2px;line-height:10px;padding:0 1px">↗</span></span>'
BLD = '<span class="ic i-sp"></span>'

# 01 三种同步来源
write('ch39-01-先分清三种', '''<table class="grid" style="width:900px;background:#fff">
<tr><th style="width:160px"></th><th>① 自己 OneDrive 里的文件夹</th><th>② 用「同步」按钮同步的团队库</th><th>③ 「添加到我的文件」的快捷方式</th></tr>
<tr><td><b>文件是谁的</b></td><td>你的</td><td>团队的（SharePoint、Teams）</td><td>同事的或团队的</td></tr>
<tr><td><b>资源管理器里在哪</b></td><td>「OneDrive - 示例科技」里的普通文件夹</td><td>左侧<b>公司名「示例科技」</b>下面，例如「销售部 - 文档」</td><td>「OneDrive - 示例科技」里，文件夹图标<b>带小箭头</b></td></tr>
<tr><td><b>不想在电脑上出现</b></td><td>设置 → 帐户 → 选择文件夹，取消勾选（第 18 章）</td><td>设置 → 帐户 → <b>停止同步</b>（39.2）</td><td>右键 → <b>删除快捷方式</b>（39.3）</td></tr>
<tr><td><b>绝对不要做</b></td><td colspan="3" style="color:#c50f1f"><b>在电脑上直接删除这个文件夹，或者删除里面的文件</b>：会把云上的也删掉，②③ 删的是同事和团队的文件</td></tr>
</table>''', ui=False)

# 02 资源管理器里看出来
tree = (tn('OneDrive - 示例科技', 'i-od-blue', 0) + tn('报价', lv=1) + tn('周报', lv=1) +
        f'<div class="n l1 hl-o">{SC} 华东项目</div>' +
        '<div class="n hl"><span class="ic i-sp"></span> 示例科技</div>' + tn('销售部 - 文档', lv=1, cls='on') + tn('此电脑', 'i-pc'))
rows = '''<tr><td><span class="ic i-folder"></span> 模板</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 客户资料</td><td><span class="ic i-st-ok"></span></td><td>2026/12/23 15:12</td><td>文件夹</td></tr>
<tr><td><span class="ic i-excel"></span> 销售部报价汇总.xlsx</td><td><span class="ic i-st-ok"></span> <span class="ic i-st-share"></span></td><td>2026/12/22 10:12</td><td>Excel 工作表</td></tr>'''
write('ch39-02-在资源管理器里认出来', explorer('销售部 - 文档', '› 示例科技 › 销售部 - 文档', tree, rows, status='3 个项目'),
      note='红框：公司名「示例科技」下面的是用「同步」按钮同步的团队库（②）。橙框：「OneDrive - 示例科技」里带小箭头的是快捷方式（③）。其他是你自己的文件夹（①）。')

# 03 设置 → 帐户 → 停止同步
content = '''<h3>帐户</h3>
<div class="blk"><span class="ic lg i-od-blue"></span><div class="tx"><b>张三</b><div class="sub">zhangsan@sample.com.cn · OneDrive - 示例科技</div></div><span class="btn">取消链接此电脑</span></div>
<div class="blk" style="display:block"><b>选择文件夹</b><div class="sub" style="margin:4px 0">选择要在此设备上显示的文件夹</div><span class="btn">选择文件夹</span></div>
<div class="sec">正在同步的位置</div>
<div class="blk"><span class="ic lg i-sp"></span><div class="tx"><b>销售部 - 文档</b><div class="sub">示例科技 · https://sample.sharepoint.cn/sites/sales</div></div>
<span style="color:#0067b8;white-space:nowrap" class="hl">停止同步</span>　<span style="color:#0067b8;white-space:nowrap">选择文件夹</span></div>'''
write('ch39-03-设置里的停止同步', settings('acct', content),
      note='OneDrive 设置 → 帐户：下面列出用「同步」按钮同步的团队库。点这个库那一行的「停止同步」（红框）。只列出 ② 团队库，快捷方式 ③ 不在这里。')

write('ch39-04-停止同步确认', '''<div class="dlg" style="width:480px">
<h4><span class="ic i-sp"></span> 停止同步此位置?</h4>
<div>将停止同步“销售部 - 文档”。已经下载到此电脑上的文件会保留在电脑上，但不再同步。云中的文件不会受到影响。</div>
<div class="btns"><span class="btn p hl">停止同步</span><span class="btn">取消</span></div></div>''',
      note='点「停止同步」确认。提示的具体文字以实际为准。')

# 05 资源管理器 右键快捷方式
tree = tn('OneDrive - 示例科技', 'i-od-blue', 0, 'on') + tn('报价', lv=1) + f'<div class="n l1">{SC} 华东项目</div>'
rows = f'''<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr class="sel"><td>{SC} 华东项目</td><td><span class="ic i-st-cloud"></span> <span class="ic i-st-share"></span></td><td>2026/12/15 11:20</td><td>文件夹</td></tr>
<tr><td colspan="4" style="height:250px"></td></tr>'''
ex = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tree, rows, status='已选择 1 个项目')
m = '''<div class="menu abs" style="left:420px;top:180px;width:240px"><div class="mi">打开</div><div class="sep"></div>
<div class="mi"><span class="ic i-st-share"></span>共享</div><div class="mi">查看联机</div>
<div class="mi hl"><span class="ic i-od-blue"></span>删除快捷方式</div><div class="sep"></div><div class="mi">复制</div><div class="mi muted">删除（不要点）</div><div class="sep"></div><div class="mi muted">显示更多选项</div></div>'''
write('ch39-05-资源管理器里删除快捷方式', '<div style="position:relative">' + ex + m + '</div>',
      note='在带小箭头的「华东项目」上点右键，选「删除快捷方式」（红框）。菜单里没有时，点「显示更多选项」→「OneDrive」→「删除快捷方式」。不要点「删除」。')

# 06 网页删除快捷方式
rows = [('i-folder', '报价', ['12月20日', '张三', '专用'], False)]
page = od_page(rows, cmd='<span>打开</span><span>共享</span><span class="hl" style="padding:2px 8px">删除快捷方式</span><span class="muted">已选择 1 项</span>')
page = page.replace('</table>', f'<tr class="sel"><td><div class="namecell">{SC}华东项目</div></td><td>12月15日</td><td>李四</td><td>已共享</td></tr></table>')
write('ch39-06-网页上删除快捷方式', page,
      note='也可以在 OneDrive 网页版「我的文件」里选中快捷方式，点命令栏上的「删除快捷方式」（红框；也可能叫「从我的文件中删除快捷方式」）。')

# 07 停止同步后留下的文件夹
tree = tn('示例科技', 'i-folder', 0) + tn('销售部 - 文档', lv=1, cls='on') + tn('此电脑', 'i-pc')
rows = '''<tr><th>名称</th><th class="hl">状态</th><th>修改日期</th><th>类型</th></tr>
<tr><td><span class="ic i-folder"></span> 客户资料</td><td></td><td>2026/12/23 15:12</td><td>文件夹</td></tr>
<tr><td><span class="ic i-excel"></span> 销售部报价汇总.xlsx</td><td></td><td>2026/12/22 10:12</td><td>Excel 工作表</td></tr>'''
write('ch39-07-停止同步后留下的文件夹', explorer('销售部 - 文档', '› 示例科技 › 销售部 - 文档', tree, '', status='2 个项目', head=rows),
      note='停止同步后，电脑上留下的「销售部 - 文档」变成普通文件夹：「状态」列（红框）是空的，没有云朵和绿色勾。只有已经下载过的文件会留下。')
