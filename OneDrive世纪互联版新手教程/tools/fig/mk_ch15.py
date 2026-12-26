#!/usr/bin/env python3
# 第 15 章　新员工第一天设置清单 的示意图
from mk_odc import *

# 15-01 打开 OneDrive 设置：云朵 → 齿轮 → 设置
write('ch15-01-打开OneDrive设置', '<div style="position:relative;width:620px;height:350px">' + '''
<div class="abs" style="left:0;top:0">''' + flyout('''
  <div class="status"><span class="ic i-st-ok lg"></span><div><b>你的文件已同步</b><div class="small">OneDrive - 示例科技</div></div></div>
  <div class="row"><span class="ic i-excel"></span><div>报价单.xlsx<div class="sub">已上传到 报价 · 刚刚</div></div></div>
  <div class="row"><span class="ic i-word"></span><div>产品介绍.docx<div class="sub">已下载 · 5 分钟前</div></div></div>
  <div class="ff"><span>打开文件夹</span><span>在线查看</span></div>''', width=360).replace('<span class="ic i-gear"></span>', '<span class="ic i-gear hl"></span><span class="badge" style="margin-left:4px">1</span>') + '''</div>
<div class="menu abs" style="left:300px;top:46px;width:240px">
  <div class="mi on hl-o">设置<span class="badge o" style="margin-left:auto">2</span></div>
  <div class="mi">暂停同步 <span class="k">›</span></div>
  <div class="sep"></div>
  <div class="mi">获取帮助</div><div class="mi">发送反馈</div>
  <div class="sep"></div>
  <div class="mi">退出 OneDrive</div>
</div>
<div class="abs" style="left:0;bottom:0;width:620px">''' + tray(extra='') .replace('width:520px', 'width:620px') + '</div></div>',
      note='点任务栏右下角的蓝色云朵，在弹出窗口右上角点 ① 齿轮（「帮助和设置」），再点 ② 「设置」。菜单里各项的顺序以你电脑上显示的为准。')

# 15-02 同步和备份页（含高级设置里的文件随选）
write('ch15-02-同步和备份页', settings_win('同步和备份', f'''
{row('备份重要的电脑文件夹', '<span class="btn hl-b">管理备份</span>', '桌面、文档、图片（15.3 节）')}
<div class="set-h">首选项</div>
{row('在我登录到 Windows 时启动 OneDrive', 'on', '', 'hl-o')}
{row('当此设备连接到按流量计费的网络时暂停同步', 'on')}
{row('当此设备处于节电模式时暂停同步', 'on')}
<div class="set-h hl" style="display:inline-block;padding:2px 6px">高级设置 ▲</div>
<div class="set-row" style="display:block">
 <div><b>文件随选</b> <span class="small">（Files On-Demand，本书叫"按需文件"）</span></div>
 <div class="small" style="margin:4px 0 8px">节省磁盘空间，或下载所有文件以便脱机使用。</div>
 <span class="btn p" style="position:relative">释放磁盘空间</span> <span class="btn">下载所有文件</span>
 <span class="tag g" style="margin-left:8px">当前：释放磁盘空间</span>
</div>
{row('上传速率', '<span class="small">不限制</span>')}
''', width=820, height=300),
      note='蓝色虚线框：「管理备份」（15.3 节）。橙框：开机自动启动（15.4 节）。红框：展开「高级设置」，「文件随选」保持「释放磁盘空间」（15.2 节）。各项的中文措辞以你电脑上显示的为准。')

# 15-03 管理备份
write('ch15-03-管理备份', STYLE + '''<div class="dlg" style="width:600px">
<h4>备份此电脑上的文件夹</h4>
<div class="small">打开备份后，这些文件夹中的文件会同步到 OneDrive - 示例科技，在其他设备上也能访问。</div>
<div style="display:flex;gap:12px;margin:16px 0" class="hl">
 <div class="card" style="flex:1;text-align:center"><span class="ic i-folder lg"></span><div>桌面</div><div class="small">未备份</div><span class="sw off"></span></div>
 <div class="card" style="flex:1;text-align:center"><span class="ic i-folder lg"></span><div>文档</div><div class="small">未备份</div><span class="sw off"></span></div>
 <div class="card" style="flex:1;text-align:center"><span class="ic i-folder lg"></span><div>图片</div><div class="small">未备份</div><span class="sw off"></span></div>
</div>
<div class="btns"><span class="btn">取消</span><span class="btn p hl-o">保存更改</span></div>
</div>''', note='红框：三个文件夹各有一个开关，显示「未备份」或已备份。公司要求备份时，打开开关，再点橙框「保存更改」。公司没有要求时，保持现状，点「取消」。')

# 15-04 通知页
write('ch15-04-通知页', settings_win('通知', f'''
{row('在云中删除许多文件时通知我', 'on', '你或别处一次删除大量文件时，先提醒你确认', 'hl')}
{row('同步自动暂停时通知我', 'on')}
{row('其他人与我共享文件或编辑我共享的文件时通知我', 'on')}
<div class="note" style="margin-top:12px">这一页的项目数量和措辞随 OneDrive 版本不同。<br>找和"删除"有关的那一项，保持打开。</div>
''', width=780, nav_hl='hl-o', height=330),
      note='橙框：左侧的「通知」。红框：和云上删除文件有关的提醒，保持打开（15.5 节）。')

# 15-05 Word 自动保存
write('ch15-05-Word自动保存', STYLE + '''<div class="col-flex">
<div class="win" style="width:760px">
  <div style="height:40px;background:#185abd;color:#fff;display:flex;align-items:center;gap:12px;padding:0 12px;font-size:13px">
    <span class="hl" style="display:inline-flex;gap:6px;align-items:center;padding:2px 6px">自动保存 <span class="sw" style="background:#fff"><i style="z-index:2;position:absolute;right:3px;top:3px;width:14px;height:14px;border-radius:50%;background:#185abd"></i></span><b style="font-size:12px">开</b></span>
    <span style="flex:1;text-align:center" class="hl-o">产品介绍.docx · 已保存到 OneDrive - 示例科技 ▼</span>
    <span style="width:26px;height:26px;border-radius:50%;background:#c7e0f4;color:#0f548c;display:flex;align-items:center;justify-content:center;font-size:11px;font-weight:700">张三</span>
  </div>
  <div style="height:70px;background:#f3f3f3;padding:8px 14px;font-size:13px;color:#333">文件　开始　插入　设计　布局　引用　邮件　审阅　视图</div>
</div>
<div class="dlg" style="width:760px;padding:16px 20px">
  <h4>Word 选项 › 保存</h4>
  <div style="line-height:2.2">
  <div class="hl-o" style="display:inline-block;padding:0 6px"><span class="cb on"></span> 默认情况下在 Word 中自动保存 OneDrive 和 SharePoint Online 文件</div>
  <div><span class="cb on"></span> 保存自动恢复信息时间间隔 10 分钟</div>
  </div>
</div></div>''', note='上：Word 左上角的「自动保存」开关是「开」，红框；文件名旁边显示保存在 OneDrive，橙框。下：文件 → 选项 → 保存 里的默认设置，保持勾选。选项文字以你电脑上的 Word 为准。')

# 15-06 固定到快速访问
write('ch15-06-固定到快速访问', '<div style="position:relative">' + explorer('› 主文件夹', [
    ('<span class="ic i-folder"></span>主文件夹', 'on'),
    ('<span class="ic i-od-blue"></span>OneDrive - 示例科技', 'hl'),
    ('<span class="ic i-pc"></span>此电脑', ''),
    ('<span class="ic i-folder"></span>本地磁盘 (C:)', 'l1'),
], [
    ['<b>快速访问</b>', '', '', '', ''],
    ['<span class="ic i-folder"></span> 桌面', '', '', '文件夹', ''],
    ['<span class="ic i-folder"></span> 下载', '', '', '文件夹', ''],
    ['<span class="ic i-folder"></span> 文档', '', '', '文件夹', ''],
    ('sel', ['<span class="ic i-od-blue"></span> OneDrive - 示例科技', '', '', '文件夹（已固定）', '']),
], title='主文件夹', height=300, status='') + '''
<div class="menu abs" style="left:60px;top:300px;width:240px">
  <div class="mi">在新窗口中打开</div>
  <div class="mi on hl">固定到快速访问</div>
  <div class="mi">复制为路径</div>
  <div class="sep"></div>
  <div class="mi">属性</div>
</div></div>''', note='在左侧「OneDrive - 示例科技」上点右键，选红框「固定到快速访问」。固定后，主文件夹的「快速访问」里会出现它（蓝底那一行）。右键菜单里其他项目以你电脑上显示的为准。')

# 15-07 从 Teams 打开文件
write('ch15-07-从Teams打开文件', STYLE + '''<div class="win" style="width:900px;position:relative">
  <div class="tb" style="background:#ebebf5"><div class="t"><span class="ic i-teams"></span>Microsoft Teams</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div style="display:flex;min-height:340px">
    <div style="width:70px;background:#ebebf5;padding-top:10px;text-align:center;font-size:11px;line-height:3.4">活动<br>聊天<br><b style="color:#5b5fc7">团队</b><br>日历</div>
    <div style="width:200px;border-right:1px solid #e5e5e5;padding:12px 0">
      <div style="padding:6px 14px;font-weight:600">销售部</div>
      <div style="padding:6px 14px 6px 26px;background:#e8e8f4">常规</div>
      <div style="padding:6px 14px 6px 26px">项目讨论</div>
    </div>
    <div style="flex:1">
      <div style="display:flex;gap:22px;padding:12px 16px;border-bottom:1px solid #e5e5e5"><b>常规</b><span>帖子</span><span class="hl" style="border-bottom:3px solid #5b5fc7;padding:0 4px">文件</span><span>+</span></div>
      <table class="grid" style="width:96%;margin:10px 2%;border:none">
        <tr><th style="background:#fff;border:none;border-bottom:1px solid #ddd">名称</th><th style="background:#fff;border:none;border-bottom:1px solid #ddd">修改时间</th><th style="background:#fff;border:none;border-bottom:1px solid #ddd">修改者</th></tr>
        <tr><td style="border:none"><span class="ic i-folder"></span> 项目资料</td><td style="border:none">12月20日</td><td style="border:none">李四</td></tr>
        <tr style="background:#e8e8f4"><td style="border:none" class="hl-o"><span class="ic i-excel"></span> 报价单.xlsx</td><td style="border:none">12月22日</td><td style="border:none">王五</td></tr>
        <tr><td style="border:none"><span class="ic i-pdf"></span> 合同模板.pdf</td><td style="border:none">12月10日</td><td style="border:none">王五</td></tr>
      </table>
      <div style="padding:6px 16px;color:#5b5fc7" class="small">在 SharePoint 中打开</div>
    </div>
  </div>
  <div class="menu abs" style="left:470px;top:190px;width:200px"><div class="mi on">打开方式 <span class="k">›</span></div><div class="mi">复制链接</div><div class="mi">下载</div></div>
  <div class="menu abs" style="left:672px;top:190px;width:200px"><div class="mi">在 Teams 中打开</div><div class="mi">在桌面应用中打开</div><div class="mi">在浏览器中打开</div></div>
</div>''', note='红框：频道顶部的「文件」选项卡（新版 Teams 里可能叫「共享」）。橙框：直接点文件名，默认在 Teams 里打开。想换地方打开：在文件上点右键（或文件旁的「…」）→「打开方式」。')

# 15-08 Teams 里的文件存在哪里（原理图）
write('ch15-08-Teams文件存在哪里', '''<div class="col-flex" style="width:760px">
 <div class="row-flex">
  <div class="card blue" style="flex:1"><h5><span class="ic i-teams"></span> 团队「销售部」→ 频道「常规」→ 文件</h5>
   <div class="small">大家在频道里发的、传到「文件」里的文件</div></div>
  <div class="arrow-r">→</div>
  <div class="card green" style="flex:1"><h5><span class="ic i-sp"></span> SharePoint 站点「销售部」</h5>
   <div class="small">文档库「文档」→ 文件夹「常规」<br>sample.sharepoint.cn/sites/sales</div></div>
 </div>
 <div class="row-flex">
  <div class="card blue" style="flex:1"><h5><span class="ic i-teams"></span> 群聊、私聊里发的文件</h5>
   <div class="small">张三在聊天里发给李四的文件</div></div>
  <div class="arrow-r">→</div>
  <div class="card orange" style="flex:1"><h5><span class="ic i-od-blue"></span> 发送人（张三）的 OneDrive</h5>
   <div class="small">文件夹「Microsoft Teams Chat Files」</div></div>
 </div>
 <div class="note">Teams 只是打开文件的"窗口"，文件本身存在右边的位置。在 Teams 里改了文件，就是改了右边那一份。</div>
</div>''', ui=False)

# 15-09 检查：电脑上新建的文件出现在网页上
write('ch15-09-网页上看到新文件', browser('https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/...', '我的文件 - OneDrive', '''
<div class="od" style="width:838px">
 <div class="hdr"><span class="waffle"></span><span class="app">OneDrive</span><div class="search">搜索</div><div class="me">张三</div></div>
 <div class="main" style="min-height:240px">
  <div class="left"><div class="who">张三</div><div class="it">主页</div><div class="it on">我的文件</div><div class="it">共享</div><div class="it">回收站</div></div>
  <div class="right"><div class="crumb">我的文件</div>
   <table class="files"><tr><th>名称</th><th>修改时间</th><th>修改者</th><th>文件大小</th></tr>
   <tr><td><div class="namecell"><span class="ic i-folder"></span>报价</div></td><td>12月20日</td><td>张三</td><td>3 个项目</td></tr>
   <tr class="sel"><td><div class="namecell hl"><span class="ic i-file"></span>第一天测试-网页改名.txt</div></td><td class="hl-o">几秒前</td><td>张三</td><td>12 字节</td></tr>
   <tr><td><div class="namecell"><span class="ic i-word"></span>产品介绍.docx</div></td><td>12月18日</td><td>张三</td><td>1.2 MB</td></tr>
   </table></div>
 </div></div>''', width=840), note='红框：在电脑上新建的「第一天测试.txt」出现在网页版「我的文件」里，并已在网页上改名。橙框：修改时间是刚才。')

# 15-10 被公司策略锁定的灰色选项
write('ch15-10-被锁定的灰色选项', settings_win('同步和备份', f'''
{row('备份重要的电脑文件夹', '<span class="btn" style="color:#aaa;border-color:#ccc">管理备份</span>', '桌面、文档、图片', 'dim hl')}
<div class="set-h">首选项</div>
{row('在我登录到 Windows 时启动 OneDrive', 'dis', '', 'dim hl-o')}
{row('当此设备连接到按流量计费的网络时暂停同步', 'on')}
<div class="note" style="margin-top:12px"><span class="ic i-lockf"></span> 某些设置由你的组织管理。</div>
''', width=780, height=330),
      note='红框、橙框：按钮或开关是灰色的，点了没反应，说明公司（IT）已经统一设定好了这一项。灰色本身不是故障。提示文字是否出现、怎么写，以你电脑上显示的为准。')
