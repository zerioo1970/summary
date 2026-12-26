from odpage import *
CMD = '<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>'
BASE = ['报价', '周报', '项目资料', '客户名单', '产品介绍', '合同模板']

def with_search(html, text, hl=True):
    box = f'<div class="search{" hl" if hl else ""}" style="color:#242424">{text}</div>'
    return html.replace('<div class="search">搜索</div>', box, 1)

# 01 搜索框位置和下拉建议
sugg = '''<div class="menu abs" style="left:150px;top:-2px;width:420px">
<div class="mi small muted">文件</div>
<div class="mi on"><span class="ic i-excel"></span>报价单.xlsx<span class="k">我的文件 › 报价</span></div>
<div class="mi"><span class="ic i-folder"></span>报价<span class="k">我的文件</span></div>
<div class="sep"></div>
<div class="mi hl-o" style="color:#0f6cbd">按回车查看「报价」的全部结果</div></div>'''
write('ch08-01-搜索框和下拉建议', with_search(od(CMD, '我的文件', head() + rows(BASE), overlay=sugg, body_h=330), '报价'),
      note='在顶部搜索框输入几个字，下面马上列出名字相近的文件；按回车键看全部结果。')

# 02 搜索结果页
res = head(cols=('time', 'who', 'size')) + '''
<tr><td><div class="namecell"><span class="ic i-excel"></span><span><b>报价</b>单.xlsx</span></div><div class="small muted" style="padding-left:26px">我的文件 › 报价</div></td><td>12月21日</td><td>张三</td><td>35 KB</td></tr>
<tr><td><div class="namecell"><span class="ic i-folder"></span><span><b>报价</b></span></div><div class="small muted" style="padding-left:26px">我的文件</div></td><td>12月20日</td><td>张三</td><td>3 个项目</td></tr>
<tr class="sel"><td><div class="namecell"><span class="ic i-word"></span>产品介绍.docx</div><div class="small muted" style="padding-left:26px">我的文件 · 内容里有「……三季度<b>报价</b>调整……」</div></td><td>12月18日</td><td>张三</td><td>1.2 MB</td></tr>
<tr><td><div class="namecell"><span class="ic i-excel"></span><span>销售部<b>报价</b>汇总.xlsx</span></div><div class="small muted" style="padding-left:26px">销售部 › 文档（李四共享）</div></td><td>12月16日</td><td>李四</td><td>210 KB</td></tr>'''
filt = '<span class="hl-b" style="padding:2px 8px">文件类型 ▼</span><span class="hl-b" style="padding:2px 8px">修改时间 ▼</span><span class="hl-b" style="padding:2px 8px">修改者 ▼</span>'
write('ch08-02-搜索结果', with_search(od(filt, '「报价」的搜索结果', res, body_h=300), '报价', hl=False),
      note='名字、内容里有「报价」的文件都会列出来，包括同事共享给你的。蓝色虚线框是筛选按钮。')

# 03 主页的最近
home = head(cols=('time', 'who')) .replace('修改时间', '打开时间') + '''
<tr><td><div class="namecell"><span class="ic i-excel"></span>报价单.xlsx</div><div class="small muted" style="padding-left:26px">我的文件 › 报价</div></td><td>今天 9:12</td><td>张三</td></tr>
<tr><td><div class="namecell"><span class="ic i-word"></span>周报-第51周.docx</div><div class="small muted" style="padding-left:26px">我的文件 › 周报</div></td><td>昨天 17:40</td><td>张三</td></tr>
<tr><td><div class="namecell"><span class="ic i-excel"></span>销售部报价汇总.xlsx</div><div class="small muted" style="padding-left:26px">销售部 › 文档</div></td><td>12月22日</td><td>李四</td></tr>
<tr><td><div class="namecell"><span class="ic i-pdf"></span>合同模板.pdf</div><div class="small muted" style="padding-left:26px">我的文件</div></td><td>12月20日</td><td>张三</td></tr>'''
page = od('<span class="hl-o" style="padding:2px 8px">最近</span><span>收藏夹</span><span>共享</span>', '主页', home, active='主页', body_h=300)
write('ch08-03-主页的最近', page.replace('<div class="it on">主页</div>', '<div class="it on hl">主页</div>'),
      note='左侧点「主页」，列出你最近打开过的文件，包括同事共享给你、团队站点里的文件，不管它放在哪个文件夹。')

# 04 排序菜单
srt = menu(['名称', ('修改时间', 'on hl'), '修改者', '文件大小', '-', '升序', ('降序', 'hl-o')], 'left:110px;top:44px;width:180px')
write('ch08-04-排序', od('<span class="plus">+ 新建</span><span>上传</span><span class="hl" style="padding:2px 6px">排序 ▼</span><span>视图</span>', '我的文件', head() + rows(BASE), overlay=srt, body_h=340),
      note='选「修改时间」+「降序」，最新改过的文件排在最上面。也可以直接点文件列表上方的列标题（名称、修改时间……）排序。')

# 05 视图
view = menu([('列表', 'on'), '紧凑列表', ('磁贴', 'hl-o')], 'left:170px;top:44px;width:150px')
write('ch08-05-视图', od('<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span class="hl" style="padding:2px 6px">视图 ▼</span>', '我的文件', head() + rows(BASE), overlay=view, body_h=330),
      note='列表：最常用，能看到时间、大小。紧凑列表：一屏显示更多行。磁贴：显示成大图标，适合找图片。')

# 06 与我共享
sh = head(cols=('time', 'who')).replace('修改者', '共享者').replace('修改时间', '共享时间') + '''
<tr><td><div class="namecell"><span class="ic i-excel"></span>销售部报价汇总.xlsx</div></td><td>12月22日</td><td>李四</td></tr>
<tr><td><div class="namecell"><span class="ic i-folder-share"></span>年终总结材料</div></td><td>12月19日</td><td>王五</td></tr>
<tr><td><div class="namecell"><span class="ic i-word"></span>客户拜访记录.docx</div></td><td>12月12日</td><td>李四</td></tr>'''
p = od('<span class="hl" style="padding:2px 8px;border-bottom:2px solid #0f6cbd">与我共享</span><span>我共享的</span>', '共享', sh, active='共享', body_h=280)
write('ch08-06-与我共享', p, note='左侧点「共享」，上面切到「与我共享」（新版界面可能叫「与你共享」），列出别人共享给你的所有文件。')

# 07 资源管理器里搜索
ex = '''<div class="win ex">
  <div class="tb"><div class="t"><span class="ic i-folder"></span>“合同”的搜索结果 - OneDrive - 示例科技</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">› OneDrive - 示例科技 › 搜索结果</div><div class="srch hl" style="color:#242424">合同</div></div>
  <div class="main" style="min-height:200px">
    <div class="tree">
      <div class="n on"><span class="ic i-od-blue"></span>OneDrive - 示例科技</div>
      <div class="n l1"><span class="ic i-folder"></span>报价</div><div class="n l1"><span class="ic i-folder"></span>项目资料</div>
      <div class="n"><span class="ic i-pc"></span>此电脑</div></div>
    <div class="list"><table>
      <tr><th>名称</th><th>状态</th><th>修改日期</th><th>文件夹</th></tr>
      <tr><td><span class="ic i-pdf"></span> 合同模板.pdf</td><td><span class="ic i-st-pin"></span></td><td>2026/12/10 11:02</td><td>OneDrive - 示例科技</td></tr>
      <tr><td><span class="ic i-word"></span> 销售合同-华东.docx</td><td><span class="ic i-st-cloud"></span></td><td>2026/11/28 16:20</td><td>项目资料</td></tr>
      <tr><td><span class="ic i-word"></span> 合同审批单.docx</td><td><span class="ic i-st-ok"></span></td><td>2026/11/03 10:05</td><td>项目资料</td></tr>
    </table></div></div>
  <div class="statusbar">3 个项目</div></div>'''
write('ch08-07-资源管理器里搜索', ex, note='先在左侧点「OneDrive - 示例科技」，再在右上角搜索框输入。蓝色云朵（仅联机可用）的文件也能按名字搜到。')
