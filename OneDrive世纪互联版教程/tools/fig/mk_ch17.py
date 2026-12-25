#!/usr/bin/env python3
# 第 17 章示意图：按需文件（文件随选）
from mk_ch10_13_ui import *

# 01 三种状态
W('ch17-01-三种状态', '''<div class="row-flex" style="width:860px">
<div class="card blue" style="flex:1"><h5><span class="ic lg i-st-cloud"></span> 仅联机可用</h5>
 <div class="small" style="line-height:1.8">· 文件在云上，电脑上<b>只有名字</b><br>· 占用电脑空间：<b>几乎为 0</b><br>· 没网：<b>打不开</b><br>· 双击时自动下载，变成右边一种</div></div>
<div class="card green" style="flex:1"><h5><span class="ic lg i-st-ok"></span> 本地可用</h5>
 <div class="small" style="line-height:1.8">· 打开过，已经下载到电脑上<br>· 占用电脑空间：<b>文件多大占多大</b><br>· 没网：<b>能打开</b><br>· 空间紧张时，Windows 可能把它变回仅联机</div></div>
<div class="card green" style="flex:1;background:#dff3e4"><h5><span class="ic lg i-st-pin"></span> 始终保留在此设备上</h5>
 <div class="small" style="line-height:1.8">· 你指定要一直留在电脑上<br>· 占用电脑空间：<b>文件多大占多大</b><br>· 没网：<b>能打开</b><br>· <b>不会</b>被自动清理</div></div>
</div><div class="note" style="width:860px;margin-top:10px">三种状态下，文件在<b>云上都有一份完整的</b>。区别只是电脑上有没有一份。</div>''', ui=False)

# 02 右键菜单
rows = '''<tr><th>名称</th><th>状态</th><th>修改日期</th><th>大小</th></tr>
<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td></td></tr>
<tr class="sel"><td><span class="ic i-pdf"></span> 合同模板.pdf</td><td><span class="ic i-st-ok"></span></td><td>2026/12/10 11:02</td><td>420 KB</td></tr>
<tr><td><span class="ic i-word"></span> 产品介绍.docx</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/18 15:40</td><td>1.2 MB</td></tr>
<tr><td colspan="4" style="height:330px"></td></tr>'''
ex = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', node('i-od-blue', 'OneDrive - 示例科技', 'on') + node('i-pc', '此电脑'), rows, status='已选择 1 个项目')
m = '''<div class="menu abs" style="left:420px;top:130px;width:260px">
<div class="mi">打开</div><div class="sep"></div>
<div class="mi"><span class="ic i-st-share"></span>共享</div>
<div class="mi hl"><span class="ic i-st-pin"></span>始终保留在此设备上</div>
<div class="mi hl-o"><span class="ic i-st-cloud"></span>释放空间</div>
<div class="mi">在线查看</div><div class="mi">版本历史</div>
<div class="sep"></div><div class="mi">复制</div><div class="mi">重命名</div><div class="mi">删除</div><div class="sep"></div><div class="mi muted">显示更多选项</div></div>'''
W('ch17-02-右键菜单', '<div style="position:relative">' + ex + m + '</div>',
  note='在文件上点右键。红框：始终保留在此设备上。橙框：释放空间。菜单里没有这两项时，点最下面的「显示更多选项」再找。')

# 03 释放空间和删除的区别
W('ch17-03-释放空间和删除', '''<table class="grid" style="width:820px;background:#fff">
<tr><th style="width:120px"></th><th style="background:#eef6ff"><span class="ic i-st-cloud"></span> 释放空间</th><th style="background:#fff0f0"><span class="ic i-trash"></span> 删除</th></tr>
<tr><td><b>电脑上</b></td><td>只剩名字（蓝色云朵）</td><td>文件消失</td></tr>
<tr><td><b>云上</b></td><td><b>完整保留</b></td><td><b>也被删除</b>，进回收站</td></tr>
<tr><td><b>其他电脑上</b></td><td>不受影响</td><td><b>也消失</b></td></tr>
<tr><td><b>共享的同事</b></td><td>照常能打开</td><td><b>打不开了</b></td></tr>
<tr><td><b>想再用</b></td><td>双击就自动下载</td><td>要去回收站还原（第 9 章）</td></tr>
<tr><td><b>适合</b></td><td>C 盘满了，文件还要留着</td><td>文件确实不要了</td></tr>
</table>''', ui=False)

# 04 文件夹始终保留
rows2 = '''<tr><th>名称</th><th>状态</th><th>修改日期</th></tr>
<tr class="sel"><td><span class="ic i-folder"></span> 报价</td><td class="hl-o"><span class="ic i-st-pin"></span></td><td>2026/12/20 9:30</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-excel"></span> 报价单.xlsx</td><td><span class="ic i-st-pin"></span></td><td>2026/12/21 10:02</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-excel"></span> 报价单-华东.xlsx</td><td><span class="ic i-st-pin"></span></td><td>2026/12/20 9:02</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-excel"></span> 报价单-华南.xlsx</td><td><span class="ic i-st-sync"></span></td><td>2026/12/19 16:40</td></tr>
<tr><td><span class="ic i-folder"></span> 周报</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/19 17:05</td></tr>'''
W('ch17-04-文件夹设为始终保留', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', node('i-od-blue', 'OneDrive - 示例科技', 'on') + node('i-folder', '报价', 'l1') + node('i-folder', '周报', 'l1'), rows2, status='已选择 1 个项目'),
  note='对「报价」文件夹选「始终保留在此设备上」后，里面的文件逐个下载（还没下完的显示两个蓝色箭头），以后放进这个文件夹的新文件也会自动下载。')

# 05 存储感知
content = '''<div class="crumb">系统 › 存储 › 存储感知</div>
<div class="blk"><div class="t"><b>自动清理用户内容</b><div class="small">磁盘空间不足时自动释放空间</div></div><span class="tg"></span></div>
<div class="blk" style="display:block"><b>本地可用的云内容</b>
 <div class="small" style="margin:6px 0 10px">如果云内容在设备上未打开的时间超过以下期限，将变为仅联机可用。</div>
 <div style="display:flex;justify-content:space-between;align-items:center"><span><span class="ic i-od-blue"></span> OneDrive - 示例科技</span>
 <span class="hl" style="border:1px solid #888;border-radius:4px;padding:3px 10px;background:#fff">30 天 <span style="font-size:10px">▼</span></span></div>
 <div class="small muted" style="margin-top:8px">可选：从不、1 天、14 天、30 天、60 天</div></div>'''
W('ch17-05-存储感知', settings('系统', '', content), note='Windows 设置 → 系统 → 存储 → 存储感知。红框：多少天没打开的「本地可用」文件会被自动变回「仅联机」。「始终保留在此设备上」的文件不受影响。')

# 06 高级设置
inner = '''<div class="odw"><div class="wrap"><div class="l"><div class="on">同步和备份</div><div>帐户</div><div>通知</div><div>关于</div></div>
<div class="r"><h3>同步和备份</h3>
<div class="card" style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px"><span>管理备份</span><span class="btn">管理备份</span></div>
<div class="small muted" style="margin:10px 0 6px">▼ 高级设置</div>
<div class="card hl" style="line-height:1.7"><b>文件随选</b><div class="small">释放磁盘空间或下载所有 OneDrive 文件</div>
<div style="margin-top:8px;display:flex;gap:8px"><span class="btn p">释放磁盘空间</span><span class="btn hl-o">下载所有文件</span></div></div>
</div></div></div>'''
W('ch17-06-高级设置里的文件随选', win('OneDrive 设置', inner, icon='<span class="ic i-od-blue"></span>'),
  note='OneDrive 设置 → 同步和备份 → 高级设置。「释放磁盘空间」是默认和推荐的做法；「下载所有文件」会把云上的所有文件都下载到电脑（橙框），文件多时会占满 C 盘，不要随便点。')

# 07 属性：大小和占用空间
W('ch17-07-属性里的占用空间', '''<div class="dlg" style="width:440px">
<h4><span class="ic i-folder"></span> 周报 属性</h4>
<div style="display:flex;gap:16px;border-bottom:1px solid #ddd;margin-bottom:12px"><span style="border-bottom:2px solid #0f6cbd;padding:4px 0">常规</span><span class="muted">共享</span><span class="muted">安全</span></div>
<table style="width:100%;font-size:13px;line-height:2.1">
<tr><td style="width:110px">类型:</td><td>文件夹</td></tr>
<tr><td>位置:</td><td>C:\\Users\\zhangsan\\OneDrive - 示例科技</td></tr>
<tr class="hl"><td>大小:</td><td>3.21 GB (3,446,700,032 字节)</td></tr>
<tr class="hl-o"><td>占用空间:</td><td>0 字节</td></tr>
<tr><td>包含:</td><td>128 个文件，6 个文件夹</td></tr></table>
<div class="btns"><span class="btn p">确定</span><span class="btn">取消</span></div></div>''',
  note='在文件夹上右键 → 属性。红框「大小」是文件本身有多大；橙框「占用空间」是在电脑硬盘上实际占了多少。全是仅联机文件时，占用空间接近 0。')
