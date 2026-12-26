#!/usr/bin/env python3
# 第 30 章示意图：只删除云上的文件，保留电脑上的
from mk_ch10_13_ui import W
from mk_odset import explorer, n as tn

# 01 目标
W('ch30-01-要达到的效果', '''<div class="row-flex" style="width:860px;align-items:center">
<div class="card" style="flex:1"><h5>现在</h5><div class="small" style="line-height:1.9">
<span class="ic i-pc"></span> 电脑：OneDrive - 示例科技\\旧项目资料 <b>有</b><br>
<span class="ic i-od-blue"></span> 云上：我的文件\\旧项目资料 <b>有</b>（占用 18 GB）</div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1"><h5>想要的结果</h5><div class="small" style="line-height:1.9">
<span class="ic i-pc"></span> 电脑：D:\\本地资料\\旧项目资料 <b>有</b>，不再同步<br>
<span class="ic i-od-blue"></span> 云上：<b>没有了</b>（进回收站，清空后空间释放）</div></div>
</div>''', ui=False)

# 02 先全部下载
rows = '''<tr class="sel"><td><span class="ic i-folder"></span> 旧项目资料</td><td><span class="ic i-st-pin"></span></td><td>2026/06/30 17:20</td><td>文件夹</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-word"></span> 投标文件-2025.docx</td><td><span class="ic i-st-pin"></span></td><td>2025/11/02 9:10</td><td>Word 文档</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-pdf"></span> 合同扫描件.pdf</td><td><span class="ic i-st-pin"></span></td><td>2025/12/15 14:30</td><td>PDF 文件</td></tr>
<tr><td style="padding-left:30px"><span class="ic i-img"></span> 现场照片-01.jpg</td><td class="hl"><span class="ic i-st-sync"></span></td><td>2026/03/08 10:22</td><td>JPG 文件</td></tr>'''
W('ch30-02-先全部下载到电脑', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tn('OneDrive - 示例科技', 'i-od-blue', 0, 'on') + tn('旧项目资料', lv=1), rows, status='已选择 1 个项目'),
  note='第 1 步：在「旧项目资料」上右键 →「始终保留在此设备上」，等所有文件都变成绿色实心勾。红框里还是两个蓝色箭头，说明还没下载完，要等。')

# 03 复制到 D 盘
rows = '''<tr class="sel"><td class="hl"><span class="ic i-folder"></span> 旧项目资料</td><td>2026/12/26 10:05</td><td>文件夹</td><td></td></tr>'''
W('ch30-03-复制到D盘', explorer('本地资料', '› 此电脑 › 本地磁盘 (D:) › 本地资料', tn('此电脑', 'i-pc') + tn('本地磁盘 (D:)', lv=1) + tn('本地资料', lv=2, cls='on'), rows,
  head='<tr><th>名称</th><th>修改日期</th><th>类型</th><th>大小</th></tr>', status='1 个项目'),
  note='第 2 步：复制到 D:\\本地资料。这里没有「状态」列，也没有云朵或绿色勾，说明它不在 OneDrive 里，是普通的本机文件夹。')

# 04 核对数量
W('ch30-04-核对大小和数量', '''<div class="row-flex" style="width:820px">
<div class="dlg" style="flex:1;width:auto"><h4><span class="ic i-folder"></span> 旧项目资料 属性（OneDrive 里）</h4>
<div class="small" style="line-height:2">位置: C:\\Users\\zhangsan\\OneDrive - 示例科技<br><span class="hl">大小: 18.2 GB</span><br><span class="hl-o">包含: 2,316 个文件，84 个文件夹</span></div></div>
<div class="dlg" style="flex:1;width:auto"><h4><span class="ic i-folder"></span> 旧项目资料 属性（D 盘）</h4>
<div class="small" style="line-height:2">位置: D:\\本地资料<br><span class="hl">大小: 18.2 GB</span><br><span class="hl-o">包含: 2,316 个文件，84 个文件夹</span></div></div>
</div>''', note='第 3 步：在两个文件夹上分别右键 → 属性，「大小」和「包含」的文件数一样，才说明复制完整。')

# 05 错误做法
W('ch30-05-错误做法网页上直接删', '''<div class="card red" style="width:820px">
<h5><span class="ic i-x"></span> 错误做法：直接在 OneDrive 网页版里删除</h5>
<div class="row-flex" style="margin-top:8px;align-items:center">
<div class="card" style="flex:1"><div class="small">网页版</div><span class="ic i-folder"></span> 旧项目资料 → <b>删除</b></div>
<div class="arrow-r" style="color:#e06666">→</div>
<div class="card" style="flex:1"><div class="small">云上</div>删除，进回收站</div>
<div class="arrow-r" style="color:#e06666">→</div>
<div class="card" style="flex:1"><div class="small">你的电脑</div><b style="color:#c50f1f">也被删除</b>，电脑回收站里也没有</div>
</div></div>''', ui=False)

# 06 删除后检查
W('ch30-06-完成后的检查', '''<table class="grid" style="width:820px;background:#fff">
<tr><th style="width:220px">检查哪里</th><th>正确的样子</th></tr>
<tr><td><span class="ic i-folder"></span> D:\\本地资料\\旧项目资料</td><td>文件都在，能打开；没有云朵、绿色勾等状态图标</td></tr>
<tr><td><span class="ic i-od-blue"></span> 电脑上的 OneDrive 文件夹</td><td>没有「旧项目资料」了</td></tr>
<tr><td><span class="ic i-od-blue"></span> OneDrive 网页版「我的文件」</td><td>没有「旧项目资料」了</td></tr>
<tr><td><span class="ic i-trash"></span> OneDrive 网页版回收站</td><td>有「旧项目资料」（93 天内反悔还能还原）</td></tr>
<tr><td>OneDrive 设置 → 帐户 → 已用空间</td><td>清空回收站后才会变少（第 45 章）</td></tr>
</table>''', ui=False)
