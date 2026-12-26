#!/usr/bin/env python3
# 第 34 章示意图：大面积误删、误改或中病毒后整体还原
from mk import write, browser
from odpage import od, head, rows, menu
from mk_odset import explorer, n as tn

r = '''<tr><td><span class="ic i-file"></span> 报价单.xlsx.locked</td><td><span class="ic i-st-sync"></span></td><td>2026/12/27 2:14</td><td>LOCKED 文件</td></tr>
<tr><td><span class="ic i-file"></span> 产品介绍.docx.locked</td><td><span class="ic i-st-sync"></span></td><td>2026/12/27 2:14</td><td>LOCKED 文件</td></tr>
<tr><td><span class="ic i-file"></span> 合同模板.pdf.locked</td><td><span class="ic i-st-sync"></span></td><td>2026/12/27 2:15</td><td>LOCKED 文件</td></tr>
<tr class="sel"><td class="hl"><span class="ic i-file"></span> 如何恢复你的文件.txt</td><td><span class="ic i-st-sync"></span></td><td>2026/12/27 2:15</td><td>文本文档</td></tr>'''
write('ch34-01-中勒索病毒后的样子', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tn('OneDrive - 示例科技', 'i-od-blue', 0, 'on'), r, status='4 个项目'),
      note='勒索病毒的典型样子：文件名后面多了奇怪的扩展名、图标变成白纸、打不开，还多了一个"如何恢复文件"的说明。状态是两个蓝色箭头，说明被加密的文件正在被同步到云上。（虚构示例）')

write('ch34-02-发现后马上做的三件事', '''<div class="row-flex" style="width:860px">
<div class="card red" style="flex:1"><h5><span class="badge">1</span> 断网</h5><div class="small">拔网线，或者点任务栏的网络图标关掉 WLAN。阻止病毒继续扩散，也阻止更多坏文件同步上去</div></div>
<div class="card red" style="flex:1"><h5><span class="badge">2</span> 暂停同步</h5><div class="small">任务栏云朵 → 齿轮 → 暂停同步 → 24 小时。误删误改（不是病毒）时，这一步最关键</div></div>
<div class="card red" style="flex:1"><h5><span class="badge">3</span> 马上通知 IT</h5><div class="small">打电话或用别的设备发消息。中病毒是安全事件，不要自己处理，不要付赎金</div></div>
</div>''', ui=False)

g = menu(['OneDrive 设置', ('还原你的 OneDrive', 'on hl'), '-', '帮助', '反馈'], 'right:20px;top:2px;width:220px')
write('ch34-03-设置里的还原入口', od('<span class="plus">+ 新建</span><span>上传</span>', '我的文件', head() + rows(['报价', '周报', '项目资料']), overlay=g, body_h=300).replace('<span class="ic i-gear w"></span>', '<span class="hl" style="padding:2px;display:inline-flex"><span class="ic i-gear w"></span></span>'),
      note='在 OneDrive 网页版右上角点齿轮（上方红框），选「还原你的 OneDrive」（菜单里红框）。也可能要先点「OneDrive 设置」，再在左侧点「还原你的 OneDrive」。')

page = '''<div style="padding:22px 28px;background:#fff;font-size:13px;line-height:1.8">
<div style="font-size:22px;font-weight:600">还原你的 OneDrive</div>
<div class="small">如果出现问题，可以将 OneDrive 还原到以前的时间。选择一个日期，然后选择要撤消的活动。</div>
<div style="margin:14px 0 6px"><b>选择日期</b></div>
<div class="hl" style="border:1px solid #888;border-radius:4px;padding:5px 10px;width:260px">自定义日期和时间 <span style="font-size:10px">▼</span></div>
<div class="menu" style="width:260px;margin-top:4px"><div class="mi">昨天</div><div class="mi">一周前</div><div class="mi">三周前</div><div class="mi on">自定义日期和时间</div></div>
</div>'''
write('ch34-04-选择还原日期', browser('https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/_layouts/15/onedrive.aspx?...', '还原你的 OneDrive', page, width=760, tabicon='<span class="ic i-od-blue"></span>'),
      note='选一个日期。知道出事的大概时间时，选「自定义日期和时间」，下一步用活动图表找准时间点。')

bars = ''.join(f'<div style="flex:1;height:{h}px;background:{"#c50f1f" if h>60 else "#0f6cbd"};align-self:flex-end"></div>' for h in [6,4,8,5,3,7,9,4,6,5,8,3,4,6,5,7,4,3,6,8,5,4,7,6,3,5,4,6,110,95])
page = f'''<div style="padding:18px 24px;background:#fff;font-size:13px;line-height:1.7">
<div style="font-size:20px;font-weight:600">还原你的 OneDrive</div>
<div style="margin:10px 0 4px"><b>每天的文件活动（过去 30 天）</b></div>
<div class="hl-o" style="display:flex;gap:4px;height:120px;border-bottom:1px solid #999;padding:4px">{bars}</div>
<div class="small muted" style="display:flex;justify-content:space-between"><span>11月28日</span><span>12月26日 12月27日</span></div>
<div style="margin:12px 0 4px"><b>活动（从最近开始）</b></div>
<table class="grid" style="width:100%">
<tr><th style="width:28px"></th><th>时间</th><th>活动</th><th>文件</th></tr>
<tr><td>√</td><td>12月27日 2:15</td><td>已编辑</td><td>如何恢复你的文件.txt 等 1,203 个文件</td></tr>
<tr class="hl"><td>√</td><td>12月27日 2:14</td><td>已重命名</td><td>报价单.xlsx → 报价单.xlsx.locked</td></tr>
<tr><td></td><td>12月26日 17:40</td><td>已编辑</td><td>周报-第52周.docx</td></tr>
</table>
<div style="display:flex;justify-content:flex-end;margin-top:12px"><span class="btn p hl-b">还原</span></div></div>'''
write('ch34-05-活动图表和选择时间点', browser('https://sample-my.sharepoint.cn/...', '还原你的 OneDrive', page, width=780, tabicon='<span class="ic i-od-blue"></span>'),
      note='橙框：活动图表，最右边两天的柱子突然变高（红色），就是出事的时间。红框：在活动列表里选中出事的第一条活动，它和它之后的所有改动都会被撤消。蓝色虚线框：确认后点「还原」。界面以实际为准。')

write('ch34-06-还原后的结果', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:260px">还原前的情况</th><th>还原后</th></tr>
<tr><td>文件被删除</td><td>回到原位</td></tr>
<tr><td>文件被改乱、被加密</td><td>回到还原时间点的内容</td></tr>
<tr><td>文件被改名（例如加了 .locked）</td><td>名字改回去</td></tr>
<tr><td>还原时间点<b>之后新建</b>的文件</td><td><b>移到回收站</b>（需要的话从回收站还原）</td></tr>
<tr><td>已经从回收站<b>永久删除</b>的文件</td><td>找不回</td></tr>
<tr><td>团队 SharePoint、Teams 里的文件</td><td><b>不受影响</b>：要由团队站点管理员还原文档库</td></tr>
</table>''', ui=False)
