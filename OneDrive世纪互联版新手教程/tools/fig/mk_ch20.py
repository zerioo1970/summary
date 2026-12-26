from mk_odset import *
from mk import browser

# 20-01 原理：团队文件放在哪里
write('ch20-01-团队文件放在哪里', '''<div class="col-flex" style="width:760px">
<div class="row-flex">
 <div class="card" style="flex:1;border-color:#8b8fe0;background:#f3f3ff"><h5><span class="ic i-teams"></span> Teams 团队「销售部」</h5>
 <div class="small" style="line-height:1.8">频道「常规」→ 顶部的「文件」选项卡<br>频道「报价」→ 顶部的「文件」选项卡</div></div>
 <div class="arrow-r">→</div>
 <div class="card green" style="flex:1.2"><h5><span class="ic i-sp"></span> SharePoint 站点「销售部」</h5>
 <div class="small" style="line-height:1.8">https://sample.sharepoint.cn/sites/sales<br>文档库「文档」<br>　├ 常规（频道「常规」的文件）<br>　└ 报价（频道「报价」的文件）</div></div>
</div>
<div class="note">Teams 频道里的「文件」就是 SharePoint 文档库里的文件夹。两边看到的是同一批文件，在哪边改，另一边都跟着变。</div>
</div>''', ui=False)

# 20-02 SharePoint 文档库命令栏
sp = '''<div class="sp">
<div class="shdr"><span class="waffle"></span><b>SharePoint</b><div style="flex:1;max-width:340px;margin:0 auto;height:28px;background:#f3f2f1;border-radius:4px;color:#777;display:flex;align-items:center;padding:0 10px">搜索此库</div><span class="ic i-gear"></span><span style="width:28px;height:28px;border-radius:50%;background:#c7e0f4;color:#0f548c;font-size:11px;font-weight:700;display:flex;align-items:center;justify-content:center">张三</span></div>
<div class="stitle"><span class="logo">销</span><div><div style="font-size:20px;font-weight:600">销售部</div><div class="small">主页　文档　笔记本　页面　网站内容</div></div></div>
<div class="cmd"><span style="color:#fff;background:#0f6cbd;border-radius:4px;padding:3px 10px">+ 新建</span><span>上传</span><span>共享</span><span>复制链接</span>
<span class="hl" style="padding:0 4px"><span class="ic i-st-sync"></span> 同步</span><span class="badge" style="width:20px;height:20px;font-size:12px;margin-left:-8px">1</span>
<span class="hl-o" style="padding:0 4px"><span class="ic i-short"></span> 添加到我的文件</span><span class="badge o" style="width:20px;height:20px;font-size:12px;margin-left:-8px">2</span><span>…</span></div>
<div style="padding:12px 20px 4px;font-size:17px;font-weight:600">文档</div>
<table><tr><th>名称</th><th>修改时间</th><th>修改者</th></tr>
<tr><td><span class="ic i-folder"></span> 常规</td><td>12月21日</td><td>王五</td></tr>
<tr><td><span class="ic i-folder"></span> 报价</td><td>12月22日</td><td>李四</td></tr>
<tr><td><span class="ic i-excel"></span> 2026年客户名单.xlsx</td><td>12月22日</td><td>张三</td></tr>
<tr><td><span class="ic i-pdf"></span> 合同模板.pdf</td><td>12月10日</td><td>王五</td></tr></table>
</div>'''
write('ch20-02-文档库的同步和添加按钮', browser('https://sample.sharepoint.cn/sites/sales/Shared%20Documents/...', '文档 - 销售部', sp, width=860, tabicon='<span class="ic i-sp"></span>'),
      note='① 红框「同步」：把整个库同步到这台电脑。② 橙框「添加到我的文件」：在你的 OneDrive 里放一个快捷方式。按钮可能显示为「向我的文件添加快捷方式」「添加 OneDrive 的快捷方式」等；窗口窄时可能收在「…」里。')

# 20-03 浏览器询问是否打开 OneDrive
write('ch20-03-浏览器询问打开OneDrive', '''<div class="browser" style="width:720px">
<div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><div class="addr"><span class="lock"></span><span class="u">https://sample.sharepoint.cn/sites/sales/...</span></div></div>
<div style="height:230px;background:#fafafa;position:relative">
 <div class="dlg abs" style="left:150px;top:12px;width:420px;padding:18px 20px">
  <div>此站点正在尝试打开 Microsoft OneDrive。</div>
  <div class="small" style="margin:8px 0">https://sample.sharepoint.cn</div>
  <div style="font-size:13px"><span class="cb"></span> 始终允许 sample.sharepoint.cn 在关联的应用中打开此类链接</div>
  <div class="btns"><span class="btn p hl">打开</span><span class="btn">取消</span></div>
 </div>
</div></div>''', note='点「同步」后 Edge 会问是否打开 Microsoft OneDrive，点「打开」。只在自己的办公电脑上勾选「始终允许」。')

# 20-04 两种方式对比（原理图）
write('ch20-04-两种方式对比', '''<table class="grid" style="width:780px;background:#fff">
<tr><th style="width:170px"></th><th><span class="ic i-st-sync"></span> 「同步」按钮</th><th><span class="ic i-short"></span> 「添加到我的文件」快捷方式</th></tr>
<tr><th>电脑上的位置</th><td>C:\\Users\\zhangsan\\<b>示例科技</b>\\销售部 - 文档<br>（不能选位置）</td><td>C:\\Users\\zhangsan\\<b>OneDrive - 示例科技</b>\\ 里面的一个文件夹</td></tr>
<tr><th>只对这台电脑有效吗</th><td>是。换一台电脑要再点一次</td><td>否。所有登录了 OneDrive 的电脑、网页版"我的文件"里都有</td></tr>
<tr><th>在网页版"我的文件"里看得到吗</th><td>看不到</td><td>看得到，图标带小箭头</td></tr>
<tr><th>微软的建议</th><td>快捷方式不可用时再用</td><td><b>推荐</b>，性能也更好</td></tr>
<tr><th>占我的 OneDrive 空间吗</th><td colspan="2">都不占。文件在团队的 SharePoint 里</td></tr>
<tr><th>在电脑上删除里面的文件</th><td colspan="2" style="color:#c50f1f"><b>两种方式都一样：会把团队云上的文件删掉，同事那边也没了</b></td></tr>
<tr><th>同一个库能两种都用吗</th><td colspan="2">不能。只能选一种（问题 2）</td></tr>
</table>''', ui=False)

# 20-05 资源管理器里的团队文件夹
tree = (n('主文件夹') + n('OneDrive - 示例科技', 'i-od-blue') + n('报价', lv=1) + n('周报', lv=1)
        + n('文档 - 市场部', 'i-short', lv=1, cls='hl-o')
        + n('示例科技', 'i-org', cls='on') + n('销售部 - 文档', 'i-sp', lv=1, cls='hl') + n('此电脑', 'i-pc'))
rows = r('销售部 - 文档', 'i-folder', 'i-st-ok', '2026/12/22 11:05')
write('ch20-05-资源管理器里的团队文件夹', explorer('示例科技', '› 示例科技', tree, rows, width=820, status='1 个项目',
      extra='<div class="note abs" style="left:250px;top:180px;width:520px">红框：用「同步」按钮同步下来的库，在「示例科技」下面。<br>橙框：用「添加到我的文件」添加的快捷方式，在「OneDrive - 示例科技」里面，图标带小箭头。<br>同一个库只能用其中一种方式，这里是两个不同团队的库。</div>'))

# 20-06 Teams 文件选项卡
write('ch20-06-Teams里的文件', '''<div class="win" style="width:860px">
<div class="tb" style="background:#ebebf5"><div class="t"><span class="ic i-teams"></span>Microsoft Teams</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
<div style="display:flex;min-height:330px">
 <div style="width:64px;background:#ebebf5;padding-top:10px;font-size:11px;text-align:center;line-height:3.4;color:#555">活动<br>聊天<br><b style="color:#5b5fc7">团队</b><br>日历</div>
 <div style="width:200px;background:#f5f5f5;border-right:1px solid #e1e1e1;padding:12px 10px;font-size:13px;line-height:2.2"><b>团队</b><br><span class="ic i-teams"></span> 销售部<br><span style="padding-left:24px;background:#e1e1f5;display:block;border-radius:4px">常规</span><span style="padding-left:24px">报价</span></div>
 <div style="flex:1">
  <div style="display:flex;gap:22px;align-items:center;padding:10px 16px;border-bottom:1px solid #e1e1e1"><b>常规</b><span>帖子</span><span class="hl" style="padding:0 4px;border-bottom:2px solid #5b5fc7;font-weight:600">文件</span><span>+</span></div>
  <div style="display:flex;gap:16px;align-items:center;padding:8px 16px;border-bottom:1px solid #eee;font-size:13px"><span>+ 新建</span><span>上传</span><span>…</span><span class="hl-o" style="margin-left:auto;padding:0 4px"><span class="ic i-sp"></span> 在 SharePoint 中打开</span></div>
  <table class="grid" style="width:96%;margin:10px 2%;border:none"><tr><th>名称</th><th>修改时间</th><th>修改者</th></tr>
  <tr><td><span class="ic i-word"></span> 产品介绍.docx</td><td>12月18日</td><td>张三</td></tr>
  <tr><td><span class="ic i-excel"></span> 报价单.xlsx</td><td>12月22日</td><td>李四</td></tr></table>
 </div>
</div></div>''', note='红框：频道顶部的「文件」选项卡。橙框：「在 SharePoint 中打开」，打开后就是浏览器里的 SharePoint 文档库页面。Teams 新旧版本按钮位置不同，可能在「…」里。')

# 20-07 删除团队文件会怎样（原理图）
write('ch20-07-删除团队文件会删掉云上的', '''<div class="col-flex" style="width:760px">
<div class="row-flex">
 <div class="card red" style="flex:1"><h5><span class="ic i-pc"></span> 张三的电脑</h5><div class="small" style="line-height:1.8">在 C:\\Users\\zhangsan\\示例科技\\销售部 - 文档 里<br>选中「报价」文件夹，按 Delete</div></div>
 <div class="arrow-r" style="color:#e06666">→</div>
 <div class="card red" style="flex:1"><h5><span class="ic i-sp"></span> 销售部 SharePoint</h5><div class="small" style="line-height:1.8">「报价」<b>从团队云上删除</b><br>进入站点回收站</div></div>
</div>
<div class="row-flex">
 <div class="card red" style="flex:1"><h5><span class="ic i-person"></span> 李四的电脑</h5><div class="small">同步的「报价」也跟着消失</div></div>
 <div class="card red" style="flex:1"><h5><span class="ic i-teams"></span> Teams 频道「报价」</h5><div class="small">「文件」选项卡里空了</div></div>
</div>
<div class="note">只是不想让这个库占你的电脑？不要删除文件夹，按第 39 章「停止同步」或「删除快捷方式」。</div>
</div>''', ui=False)

# 20-08 帐户选项卡里的团队库
write('ch20-08-帐户选项卡里的团队库', settings('acct', '''<h3>帐户</h3>
<div class="blk"><span class="ic i-od-blue lg"></span><div class="tx"><b>张三</b><div class="sub">zhangsan@sample.com.cn · OneDrive - 示例科技</div></div><span class="lnk">取消链接此电脑</span></div>
<div class="sec">正在同步的位置</div>
<div class="blk hl"><span class="ic i-sp"></span><div class="tx"><b>销售部 - 文档</b><div class="sub">C:\\Users\\zhangsan\\示例科技\\销售部 - 文档</div></div><span class="btn">选择文件夹</span><span class="lnk hl-o" style="padding:0 4px">停止同步</span></div>
<div class="small" style="margin-top:12px">用「添加到我的文件」添加的快捷方式不在这个列表里，它属于你自己的 OneDrive。</div>'''),
      note='红框：用「同步」按钮同步的每个团队库都列在这里，可以「选择文件夹」只同步其中一部分。橙框：「停止同步」的正确用法见第 39 章。')
