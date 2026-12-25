#!/usr/bin/env python3
# 第 33 章示意图：找回误删的文件
from mk import write, browser

write('ch33-01-电脑回收站还原', '''<div class="win" style="width:860px">
 <div class="tb"><div class="t"><span class="ic i-trash"></span>回收站</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
 <div class="ribbon" style="display:flex;gap:18px;padding:8px 12px;border-bottom:1px solid #e5e5e5;font-size:13px"><span>清空回收站</span><span class="hl" style="padding:0 6px">还原选定的项目</span><span>还原所有项目</span></div>
 <div style="font-size:13px"><table style="width:100%;border-collapse:collapse">
 <tr><th style="text-align:left;font-weight:400;color:#555;padding:6px 10px;border-bottom:1px solid #e5e5e5">名称</th><th style="text-align:left;font-weight:400;color:#555;padding:6px 10px;border-bottom:1px solid #e5e5e5">原位置</th><th style="text-align:left;font-weight:400;color:#555;padding:6px 10px;border-bottom:1px solid #e5e5e5">删除日期</th></tr>
 <tr style="background:#cce4f7"><td style="padding:6px 10px"><span class="ic i-word"></span> 周报-第51周.docx</td><td style="padding:6px 10px">C:\\Users\\zhangsan\\OneDrive - 示例科技\\周报</td><td style="padding:6px 10px">2026/12/26 9:40</td></tr>
 <tr><td style="padding:6px 10px"><span class="ic i-file"></span> 临时笔记.txt</td><td style="padding:6px 10px">C:\\Users\\zhangsan\\Desktop</td><td style="padding:6px 10px">2026/12/25 17:02</td></tr>
 </table></div><div class="statusbar">已选择 1 个项目</div></div>''',
      note='双击桌面上的「回收站」。原位置在「OneDrive - 示例科技」里的，就是 OneDrive 的文件。选中后点「还原选定的项目」（红框），文件回到原来的文件夹，OneDrive 会把它重新上传。')

sp = '''<div class="od" style="width:898px">
 <div class="hdr" style="background:#038387"><span class="waffle"></span><span class="app">SharePoint</span><div class="search">搜索此网站</div><div class="me">张三</div></div>
 <div style="padding:12px 18px;border-bottom:1px solid #eee;display:flex;gap:10px;align-items:center"><span class="ic lg i-sp"></span><b style="font-size:17px">销售部</b></div>
 <div class="main" style="min-height:250px">
  <div class="left"><div class="it">主页</div><div class="it">文档</div><div class="it">页面</div><div class="it">网站内容</div><div class="it on hl">回收站</div></div>
  <div class="right"><div class="crumb">回收站</div>
  <table class="files"><tr><th>名称</th><th>删除日期</th><th>删除者</th><th>原始位置</th></tr>
  <tr class="sel"><td><div class="namecell"><span class="ic i-excel"></span>2027年报价模板.xlsx</div></td><td>12月26日 10:12</td><td>李四</td><td>sites/sales/Shared Documents/模板</td></tr>
  <tr><td><div class="namecell"><span class="ic i-folder"></span>旧版制度</div></td><td>12月20日 15:30</td><td>王五</td><td>sites/sales/Shared Documents</td></tr></table>
  </div></div></div>'''
write('ch33-02-团队站点的回收站', browser('https://sample.sharepoint.cn/sites/sales/_layouts/15/RecycleBin.aspx', '回收站 - 销售部', sp, width=900, tabicon='<span class="ic i-sp"></span>'),
      note='团队文件（SharePoint、Teams 的「文件」）删掉后进团队站点的回收站：打开团队站点，在左侧点「回收站」（红框）；左侧没有时点「网站内容」，再点右上角的「回收站」。操作和 OneDrive 回收站一样：选中 → 还原。')

write('ch33-03-报给IT的信息', '''<div class="card blue" style="width:640px;line-height:1.9">
<h5>找 IT 时说清楚这几项</h5>
<table class="grid" style="width:100%;background:#fff">
<tr><th style="width:150px">账号</th><td>zhangsan@sample.com.cn</td></tr>
<tr><th>丢的是什么</th><td>文件夹「2025年合同」，里面约 60 个 PDF</td></tr>
<tr><th>原来在哪里</th><td>我的文件 › 项目资料 › 2025年合同</td></tr>
<tr><th>大概什么时候没的</th><td>2026 年 8 月前后（不确定具体哪天）</td></tr>
<tr><th>已经做过的</th><td>回收站、第二阶段回收站都找过，没有</td></tr>
</table></div>''', ui=False)
