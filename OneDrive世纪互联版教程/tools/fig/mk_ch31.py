#!/usr/bin/env python3
# 第 31 章示意图：只删除电脑上的文件，保留云上的
from mk_ch10_13_ui import W
from mk_odset import explorer, n as tn

W('ch31-01-要达到的效果', '''<div class="row-flex" style="width:860px;align-items:center">
<div class="card" style="flex:1"><h5>现在</h5><div class="small" style="line-height:1.9">
<span class="ic i-pc"></span> 电脑：「项目资料」占 C 盘 25 GB<br><span class="ic i-od-blue"></span> 云上：「项目资料」有</div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1"><h5>想要的结果</h5><div class="small" style="line-height:1.9">
<span class="ic i-pc"></span> 电脑：「项目资料」还能看到名字，<b>几乎不占空间</b><br><span class="ic i-od-blue"></span> 云上：<b>完整保留</b>，同事照常能用</div></div>
</div>''', ui=False)

rows = '''<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr class="sel"><td><span class="ic i-folder"></span> 项目资料</td><td><span class="ic i-st-pin"></span></td><td>2026/12/15 11:20</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 周报</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/19 17:05</td><td>文件夹</td></tr>
<tr><td colspan="4" style="height:220px"></td></tr>'''
ex = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tn('OneDrive - 示例科技', 'i-od-blue', 0, 'on'), rows, status='已选择 1 个项目')
menu = '''<div class="menu abs" style="left:420px;top:150px;width:250px"><div class="mi">打开</div><div class="sep"></div>
<div class="mi"><span class="ic i-st-share"></span>共享</div><div class="mi"><span class="ic i-st-pin"></span>始终保留在此设备上</div>
<div class="mi hl"><span class="ic i-st-cloud"></span>释放空间</div><div class="mi">在线查看</div><div class="sep"></div><div class="mi">复制</div><div class="mi">删除</div></div>'''
W('ch31-02-右键释放空间', '<div style="position:relative">' + ex + menu + '</div>',
  note='在文件夹上右键 →「释放空间」（红框）。菜单里没有时，点「显示更多选项」再找。不要点下面的「删除」。')

W('ch31-03-释放前后的状态', '''<div class="row-flex" style="width:820px;align-items:center">
<div class="card" style="flex:1;text-align:center"><div class="small muted">释放前</div><div style="margin:10px 0"><span class="ic i-folder"></span> 项目资料 <span class="ic i-st-pin"></span></div><div class="small">绿色实心勾：始终保留，占 25 GB</div></div>
<div class="arrow-r">→</div>
<div class="card blue" style="flex:1;text-align:center"><div class="small muted">释放后</div><div style="margin:10px 0"><span class="ic i-folder"></span> 项目资料 <span class="ic i-st-cloud"></span></div><div class="small">蓝色云朵：仅联机，几乎不占空间</div></div>
</div>''', ui=False)

W('ch31-04-属性看占用空间', '''<div class="row-flex" style="width:820px">
<div class="dlg" style="flex:1;width:auto"><h4>项目资料 属性（释放前）</h4><div class="small" style="line-height:2">大小: 25.3 GB<br><span class="hl">占用空间: 25.3 GB</span></div></div>
<div class="dlg" style="flex:1;width:auto"><h4>项目资料 属性（释放后）</h4><div class="small" style="line-height:2">大小: 25.3 GB<br><span class="hl-o">占用空间: 0 字节</span></div></div>
</div>''', note='「大小」不变（文件本身还是那么大，在云上）；「占用空间」变成接近 0，说明 C 盘腾出来了。')

W('ch31-05-错误做法按Delete', '''<div class="card red" style="width:820px">
<h5><span class="ic i-x"></span> 错误做法：选中「项目资料」按 Delete 键</h5>
<div class="small" style="line-height:1.9;margin-top:6px">→ C 盘确实腾出来了<br>→ 但云上的「项目资料」<b>也被删除</b>，同事打不开，你的其他电脑上也没了<br>→ 只能去网页版回收站还原（第 9 章）</div></div>''', ui=False)
