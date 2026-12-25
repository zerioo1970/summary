#!/usr/bin/env python3
# 第 27 章示意图：使用别人共享给我的文件
from mk import write
from share_ui import od_page
from odpage import menu
from mk_odset import explorer, n as tn

SC = '<span style="position:relative;display:inline-block"><span class="ic i-folder"></span><span style="position:absolute;left:-2px;bottom:-3px;font-size:10px;background:#fff;border:1px solid #888;border-radius:2px;line-height:10px;padding:0 1px">↗</span></span>'
SHARED = [('i-excel', '销售部报价汇总.xlsx', ['12月22日', '李四', '可以编辑'], False),
          ('i-folder-share', '年终总结材料', ['12月19日', '王五', '可以查看'], False),
          ('i-folder-share', '华东项目', ['12月15日', '李四', '可以编辑'], False),
          ('i-word', '客户拜访记录.docx', ['12月12日', '李四', '可以查看'], False)]
cmd = '<span class="hl" style="padding:2px 8px;border-bottom:2px solid #0f6cbd;font-weight:600">与我共享</span><span style="color:#555">我共享的</span>'
write('ch27-01-与我共享列表', od_page(SHARED, crumb='共享', left_on='共享', cmd=cmd, cols=('名称', '共享时间', '共享者', '你的权限')),
      note='左侧「共享」→「与我共享」。「共享者」是文件的主人；「你的权限」是你能看还是能改。列名以实际为准。')

# 02 在网页里打开同事的文件
write('ch27-02-在网页里打开同事的文件', '''<div class="browser" style="width:880px">
 <div class="tabs"><div class="tab"><span class="ic i-excel"></span>销售部报价汇总.xlsx</div></div>
 <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr hl"><span class="lock"></span><span class="u">https://sample-my.sharepoint.cn/personal/<b>lisi</b>_sample_com_cn/...</span></div></div>
 <div style="height:44px;background:#107c41;color:#fff;display:flex;align-items:center;gap:16px;padding:0 14px">
  <b>Excel</b><span>销售部报价汇总.xlsx · <span class="small" style="color:#e0f0e0">已保存</span></span><span style="flex:1"></span>
  <span class="hl-o" style="padding:2px 8px;border-radius:4px;background:#0b5a2f">编辑 ▼</span><span>共享</span></div>
 <div style="height:200px;background:#fff;padding:10px">
  <table class="grid" style="width:100%"><tr><th></th><th>A</th><th>B</th><th>C</th></tr>
  <tr><th>1</th><td>产品</td><td>单价</td><td>数量</td></tr><tr><th>2</th><td>探头 A</td><td>12,000</td><td>5</td></tr><tr><th>3</th><td>主机 B</td><td>85,000</td><td>2</td></tr></table></div>
</div>''', note='红框：地址里是李四的 OneDrive（lisi），说明文件存在李四那里，不是你的。橙框：你有编辑权限时显示「编辑」，只能查看时显示「查看」。')

# 03 添加到我的文件
ov = menu(['打开', '共享', '复制链接', '-', ('<span class="ic i-od-blue"></span>添加到我的文件', 'on hl'), '下载', '详细信息'], 'left:330px;top:205px;width:210px')
rows = [list(r) for r in SHARED]; rows[2][3] = True
write('ch27-03-添加到我的文件', od_page([tuple(r) for r in rows], crumb='共享', left_on='共享', cmd=cmd, cols=('名称', '共享时间', '共享者', '你的权限'), overlay=ov, min_h=400),
      note='在别人共享给你的「文件夹」上点右键（或「…」），选「添加到我的文件」。单个文件一般没有这一项。')

# 04 我的文件里的快捷方式
rows = [('i-folder', '报价', ['12月20日', '张三', '专用'], False),
        ('i-folder', '周报', ['12月19日', '张三', '专用'], False)]
page = od_page(rows, min_h=300)
page = page.replace('</table>', f'<tr class="sel"><td><div class="namecell hl">{SC}华东项目</div></td><td>12月15日</td><td>李四</td><td>已共享</td></tr></table>')
write('ch27-04-我的文件里的快捷方式', page, note='「我的文件」里多了「华东项目」，文件夹图标左下角有一个小箭头，表示它是快捷方式，真正的文件还在李四的 OneDrive 里。')

# 05 资源管理器里的快捷方式
tree = tn('OneDrive - 示例科技', 'i-od-blue', 0, 'on') + tn('报价', lv=1) + tn('周报', lv=1) + tn('华东项目', lv=1, cls='hl')
rws = '''<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 周报</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/19 17:05</td><td>文件夹</td></tr>
<tr class="sel"><td>''' + SC + ''' 华东项目</td><td><span class="ic i-st-cloud"></span> <span class="ic i-st-share"></span></td><td>2026/12/15 11:20</td><td>文件夹</td></tr>'''
write('ch27-05-资源管理器里的快捷方式', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tree, rws, status='3 个项目'),
      note='登录了 OneDrive 客户端的电脑上，「华东项目」也出现在 OneDrive 文件夹里，可以像自己的文件夹一样打开、编辑，改动直接同步到李四的 OneDrive。')

# 06 三种方式对比
write('ch27-06-三种用法对比', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:150px"></th><th>在网页里打开</th><th>添加到我的文件（快捷方式）</th><th>下载或复制一份</th></tr>
<tr><td><b>文件在哪</b></td><td>同事的 OneDrive</td><td>同事的 OneDrive</td><td><b>你自己</b>的电脑或 OneDrive</td></tr>
<tr><td><b>看到的版本</b></td><td>永远最新</td><td>永远最新</td><td>下载那一刻的，之后不再更新</td></tr>
<tr><td><b>你改了以后</b></td><td>同事马上看到（有编辑权限时）</td><td>同事马上看到（有编辑权限时）</td><td>同事看不到，只是你自己的副本</td></tr>
<tr><td><b>占你的空间吗</b></td><td>不占</td><td>不占</td><td>占</td></tr>
<tr><td><b>同事停止共享后</b></td><td>打不开</td><td>快捷方式失效</td><td>副本还在</td></tr>
<tr><td><b>适合</b></td><td>偶尔看一下</td><td>经常要用的共享文件夹</td><td>只要一份留底（注意公司规定）</td></tr>
</table>''', ui=False)

# 07 共享被收回后
rows = [('i-folder', '报价', ['12月20日', '张三', '专用'], False)]
page = od_page(rows, min_h=260).replace('</table>', f'<tr><td><div class="namecell hl" style="color:#888">{SC}华东项目 <span class="tag gray" style="font-size:11px;padding:0 6px">无法访问</span></div></td><td>—</td><td>—</td><td>—</td></tr></table>')
write('ch27-07-共享收回后快捷方式失效', page, note='李四停止共享或离职后，你「我的文件」里的快捷方式打不开了，可能显示为无法访问或者直接消失。显示方式以实际为准。')
