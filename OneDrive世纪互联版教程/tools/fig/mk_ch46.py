#!/usr/bin/env python3
# 第 46 章示意图：电脑 C 盘被 OneDrive 占满
from mk_ch10_13_ui import W, settings
from mk_odset import explorer, n as tn

content = '''<div class="crumb">系统 › 存储</div>
<div class="blk hl" style="display:block"><div style="display:flex;justify-content:space-between"><b>本地磁盘 (C:)</b><span>已使用 231 GB，共 237 GB</span></div>
<div style="height:10px;background:#e5e5e5;border-radius:5px;margin-top:8px"><div style="width:97%;height:10px;background:#c50f1f;border-radius:5px"></div></div></div>
<div class="blk"><div class="t">应用和功能</div><span>42 GB</span></div>
<div class="blk"><div class="t">临时文件</div><span>8 GB</span></div>
<div class="blk hl-o"><div class="t">其他（包括 OneDrive 下载到电脑上的文件）</div><span>156 GB</span></div>
<div class="blk"><div class="t">系统和保留</div><span>25 GB</span></div>'''
W('ch46-01-C盘快满了', settings('系统', '', content),
  note='Windows 设置 → 系统 → 存储。红框：C 盘快满了。橙框：OneDrive 下载到电脑上的文件一般算在「其他」或「文档」等类别里。类别名称以实际为准。')

W('ch46-02-OneDrive文件夹占了多少', '''<div class="row-flex" style="width:820px">
<div class="dlg" style="flex:1;width:auto"><h4><span class="ic i-od-blue"></span> OneDrive - 示例科技 属性</h4><div class="small" style="line-height:2">大小: 312 GB<br><span class="hl">占用空间: 128 GB</span></div></div>
<div class="dlg" style="flex:1;width:auto"><h4><span class="ic i-sp"></span> 示例科技（团队库）属性</h4><div class="small" style="line-height:2">大小: 95 GB<br><span class="hl-o">占用空间: 26 GB</span></div></div>
</div>''', note='分别在「OneDrive - 示例科技」和公司名「示例科技」（同步的团队库）上右键 → 属性，看「占用空间」。两个加起来就是 OneDrive 在 C 盘上实际占的。')

tree = '<div class="n on"><span class="ic i-od-blue"></span> OneDrive - 示例科技</div>' + tn('报价', lv=1) + tn('项目资料', lv=1) + '<div class="n"><span class="ic i-sp"></span> 示例科技</div>' + tn('销售部 - 文档', lv=1) + tn('此电脑', 'i-pc')
rows = '''<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-pin"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 项目资料</td><td><span class="ic i-st-pin"></span></td><td>2026/12/15 11:20</td><td>文件夹</td></tr>
<tr><td colspan="4" style="height:240px"></td></tr>'''
ex = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tree, rows, status='2 个项目')
m = '''<div class="menu abs" style="left:150px;top:120px;width:240px"><div class="mi">在新窗口中打开</div><div class="mi">固定到快速访问</div><div class="sep"></div>
<div class="mi"><span class="ic i-st-pin"></span>始终保留在此设备上</div><div class="mi hl"><span class="ic i-st-cloud"></span>释放空间</div><div class="mi">在线查看</div><div class="sep"></div><div class="mi">属性</div></div>'''
W('ch46-03-整个OneDrive释放空间', '<div style="position:relative">' + ex + m + '</div>',
  note='在资源管理器左侧的「OneDrive - 示例科技」上点右键 →「释放空间」（红框），整个 OneDrive 的文件都变成仅联机。同步的团队库要在公司名「示例科技」下面的库上再做一次。')

W('ch46-04-谁在占C盘', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:300px">可能的原因</th><th>怎么看出来</th><th style="width:230px">处理</th></tr>
<tr><td>文件夹被设成「始终保留在此设备上」</td><td>文件夹和文件是<b>绿色实心勾</b></td><td>右键 → 释放空间（46.2）</td></tr>
<tr><td>打开过的文件都留在了电脑上</td><td>很多<b>绿色空心勾</b></td><td>释放空间；打开存储感知（第 17 章）</td></tr>
<tr><td>点过「下载所有文件」</td><td>几乎全是绿色实心勾</td><td>改回「释放磁盘空间」（第 17 章 17.5 节）</td></tr>
<tr><td>同步了很大的团队库</td><td>公司名下面的库「占用空间」很大</td><td>释放空间；或只同步需要的文件夹（第 20 章）</td></tr>
<tr><td>桌面、文档里放了大文件</td><td>备份打开时，桌面上的大文件在 OneDrive 里</td><td>释放空间，或移到 D 盘（第 41 章）</td></tr>
<tr><td>C 盘本身太小</td><td>释放后还是不够</td><td>把 OneDrive 文件夹移到 D 盘（第 22 章）</td></tr>
</table>''', ui=False)
