#!/usr/bin/env python3
# 第 16 章示意图：同步文件夹和状态图标
from mk_ch10_13_ui import *
X = '''<style>
.tc{position:relative;display:inline-block;width:40px;height:28px;vertical-align:middle}
.tc .ic{width:40px;height:28px}
.tc .bd{position:absolute;right:-4px;bottom:-4px;width:16px;height:16px;border-radius:50%;display:flex;align-items:center;justify-content:center;font-size:10px;font-weight:700;color:#fff;border:1.5px solid #fff}
.tc .bd.r{background:#c50f1f}.tc .bd.y{background:#f2a900;border-radius:2px}.tc .bd.b{background:#0f6cbd}.tc .bd.k{background:#555}.tc .bd.br{background:#8a5a2b}
.tc .bar{position:absolute;left:6px;right:6px;top:13px;height:2px;background:#555;transform:rotate(-25deg)}
.big .ic{width:28px;height:28px}
</style>'''

def tc(color='blue', badge='', cls=''):
    b = f'<span class="bd {cls}">{badge}</span>' if badge or cls else ''
    bar = '<span class="bar"></span>' if color == 'gray' else ''
    return f'<span class="tc"><span class="ic i-od-{color}"></span>{bar}{b}</span>'

# 01 文件夹和云上一一对应
W('ch16-01-电脑文件夹和云上一一对应', X + '''<div class="row-flex" style="width:860px;align-items:center">
 <div class="card" style="flex:1"><h5><span class="ic i-pc"></span> 电脑上：C:\\Users\\zhangsan\\OneDrive - 示例科技</h5>
  <div style="line-height:2;margin-top:6px"><span class="ic i-folder"></span> 报价<br><span class="ic i-folder"></span> 周报<br><span class="ic i-excel"></span> 2026年客户名单.xlsx<br><span class="ic i-word"></span> 产品介绍.docx</div></div>
 <div class="center" style="width:70px"><div style="font-size:26px;color:#0f6cbd">⇄</div><div class="small">自动同步</div></div>
 <div class="card blue" style="flex:1"><h5><span class="ic i-od-blue"></span> 云上：OneDrive 网页版「我的文件」</h5>
  <div style="line-height:2;margin-top:6px"><span class="ic i-folder"></span> 报价<br><span class="ic i-folder"></span> 周报<br><span class="ic i-excel"></span> 2026年客户名单.xlsx<br><span class="ic i-word"></span> 产品介绍.docx</div></div>
</div>''', ui=False)

# 02 文件状态图标大全
rows = [('i-st-cloud','蓝色云朵','仅联机可用','文件只在云上，电脑上只有名字，不占硬盘空间','要联网；双击时自动下载'),
        ('i-st-ok','绿色空心勾','本地可用','打开过一次，已经下载到电脑上','没网也能打开；空间紧张时可能被自动变回云朵'),
        ('i-st-pin','绿色实心勾','始终保留在此设备上','你指定要一直留在电脑上的文件','没网也能打开，不会被自动清理；占硬盘空间'),
        ('i-st-sync','两个蓝色箭头','正在同步','正在上传或下载','等它变成勾；一直不变见第 52 章'),
        ('i-st-err','红色圆圈白叉','同步出错','这个文件没能同步','点任务栏云朵看原因（16.4 节）'),
        ('i-st-share','人形图标','已共享','这个文件或文件夹共享给了别人','和上面的同步图标同时出现')]
t = '<table class="grid" style="width:860px;background:#fff"><tr><th style="width:56px">图标</th><th style="width:110px">样子</th><th style="width:140px">叫什么</th><th>意思</th><th>你要知道的</th></tr>'
for ic, look, name, mean, note in rows:
    t += f'<tr><td class="center"><span class="ic lg {ic}"></span></td><td>{look}</td><td><b>{name}</b></td><td>{mean}</td><td>{note}</td></tr>'
t += '</table>'
W('ch16-02-文件状态图标大全', X + t, ui=False)

# 03 资源管理器里的状态列
ex = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技',
  node('i-od-blue', 'OneDrive - 示例科技', 'on') + node('i-folder', '报价', 'l1') + node('i-folder', '周报', 'l1') + node('i-pc', '此电脑'),
  '''<tr><th>名称</th><th class="hl-o">状态</th><th>修改日期</th><th>大小</th></tr>
<tr><td><span class="ic i-folder"></span> 报价 <span class="badge b" style="width:18px;height:18px;font-size:11px">6</span></td><td><span class="ic i-st-ok"></span> <span class="ic i-st-share"></span></td><td>2026/12/20 9:30</td><td></td></tr>
<tr><td><span class="ic i-excel"></span> 2026年客户名单.xlsx <span class="badge b" style="width:18px;height:18px;font-size:11px">1</span></td><td><span class="ic i-st-cloud"></span></td><td>2026/12/22 10:12</td><td>86 KB</td></tr>
<tr><td><span class="ic i-word"></span> 产品介绍.docx <span class="badge b" style="width:18px;height:18px;font-size:11px">2</span></td><td><span class="ic i-st-ok"></span></td><td>2026/12/18 15:40</td><td>1.2 MB</td></tr>
<tr><td><span class="ic i-pdf"></span> 合同模板.pdf <span class="badge b" style="width:18px;height:18px;font-size:11px">3</span></td><td><span class="ic i-st-pin"></span></td><td>2026/12/10 11:02</td><td>420 KB</td></tr>
<tr><td><span class="ic i-excel"></span> 报价单-华东.xlsx <span class="badge b" style="width:18px;height:18px;font-size:11px">4</span></td><td><span class="ic i-st-sync"></span></td><td>2026/12/24 14:05</td><td>41 KB</td></tr>
<tr><td><span class="ic i-file"></span> 会议纪要?.txt <span class="badge b" style="width:18px;height:18px;font-size:11px">5</span></td><td><span class="ic i-st-err"></span></td><td>2026/12/24 14:06</td><td>2 KB</td></tr>''',
  status='6 个项目')
W('ch16-03-资源管理器里的状态列', ex, note='橙框是「状态」列。编号 1–6 对应图 16-3 的六种图标：① 仅联机 ② 本地可用 ③ 始终保留 ④ 正在同步 ⑤ 出错 ⑥ 已共享（和同步图标并排）。')

# 04 任务栏云朵的状态
tr = [(tc('blue'), '蓝色云朵', '正常，文件都已同步', '不用管'),
      (tc('blue', '', 'b') .replace('<span class="bd b"></span>', '<span class="bd b" style="font-size:9px">↓</span>'), '云朵 + 转动的箭头', '正在同步', '等它结束'),
      (tc('blue', 'II', 'k'), '云朵 + 暂停符号', '同步已暂停', '点开云朵 → 继续同步（第 21 章）'),
      (tc('blue', '×', 'r'), '云朵 + 红色圆圈白叉', '有文件同步失败', '点开看是哪个文件（16.4 节）'),
      (tc('blue', '!', 'y'), '云朵 + 黄色三角', '账号需要注意，例如空间快满', '点开看提示（第 45 章）'),
      (tc('gray'), '灰色云朵带一道斜线', '没有登录，或者没装完', '按第 14 章登录')]
t = '<table class="grid" style="width:820px;background:#fff"><tr><th style="width:70px">图标</th><th style="width:170px">样子</th><th>意思</th><th style="width:220px">怎么办</th></tr>'
for a, b, c, d in tr:
    t += f'<tr><td class="center" style="padding:10px">{a}</td><td>{b}</td><td>{c}</td><td>{d}</td></tr>'
t += '</table>'
W('ch16-04-任务栏云朵的状态', X + t, ui=False)

# 05 点开云朵的弹出窗口
fly = '''<div style="position:relative;width:420px;height:560px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px;overflow:hidden">
<div class="flyout abs" style="left:28px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear hl" style="padding:2px"></span></div>
 <div class="status hl-o" style="margin:8px"><span class="ic lg i-st-err"></span><div><b>有 1 个项目无法同步</b><div class="small">点下面带红叉的文件查看原因</div></div></div>
 <div class="row small muted">最近活动</div>
 <div class="row"><span class="ic i-excel"></span><div style="flex:1">报价单-华东.xlsx<div class="sub">已上传到 报价 · 刚刚</div></div></div>
 <div class="row"><span class="ic i-word"></span><div style="flex:1">产品介绍.docx<div class="sub">已下载 · 5 分钟前</div></div></div>
 <div class="row"><span class="ic i-st-err"></span><div style="flex:1">会议纪要?.txt<div class="sub" style="color:#c50f1f">文件名无效，无法同步</div></div></div>
 <div class="ff"><span>打开文件夹</span><span>在线查看</span><span>回收站</span></div>
</div>
<div class="taskbar abs" style="left:0;right:0;bottom:0"><div class="tray"><span>^</span><span class="hl" style="padding:2px">TRAYICON</span><span>中</span><div class="clock">14:08<br>2026/12/24</div></div></div>
</div>'''
W('ch16-05-点开云朵的弹出窗口', X + fly.replace('TRAYICON', tc('blue','×','r')), note='点任务栏右下角的云朵（下方红框，这里带红叉表示有错误）打开。橙框是总状态；下面是最近同步过的文件；右上角红框是齿轮（帮助和设置）。')

# 06 齿轮菜单
gm = '''<div style="position:relative;width:440px;height:420px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:20px;top:16px;width:360px;height:380px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear hl"></span></div>
 <div class="status"><span class="ic lg i-st-ok"></span><b>文件已同步</b></div>
</div>
<div class="menu abs" style="left:200px;top:56px;width:220px">
 <div class="mi on">设置</div><div class="mi">暂停同步 ▶</div><div class="sep"></div><div class="mi">在线查看</div><div class="mi">回收站</div><div class="sep"></div><div class="mi">获取帮助</div><div class="sep"></div><div class="mi hl-o">退出 OneDrive</div>
</div></div>'''
W('ch16-06-齿轮菜单', gm, note='点弹出窗口右上角的齿轮。「设置」在第 21 章详细讲；「退出 OneDrive」会让它停止运行，不再同步，下一次开机才会重新启动。')

# 07 新文件同步过程
steps = '''<div class="row-flex" style="width:840px;align-items:center">
<div class="card" style="flex:1;text-align:center"><div class="small muted">第 1 步：刚保存</div><div style="margin:10px 0"><span class="ic i-word"></span> 周报-第52周.docx <span class="ic i-st-sync"></span></div><div class="small">两个蓝色箭头：正在上传</div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1;text-align:center"><div class="small muted">第 2 步：几秒到几分钟后</div><div style="margin:10px 0"><span class="ic i-word"></span> 周报-第52周.docx <span class="ic i-st-ok"></span></div><div class="small">绿色勾：已同步，云上有了</div></div>
<div class="arrow-r">→</div>
<div class="card blue" style="flex:1;text-align:center"><div class="small muted">第 3 步：去网页版看</div><div style="margin:10px 0"><span class="ic i-word"></span> 周报-第52周.docx</div><div class="small">「我的文件 › 周报」里出现</div></div>
</div>'''
W('ch16-07-新文件的同步过程', steps, ui=False)

# 08 状态列不见了
ex2 = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', node('i-od-blue', 'OneDrive - 示例科技', 'on') + node('i-pc', '此电脑'),
  '''<tr><th class="hl">名称</th><th>修改日期</th><th>类型</th><th>大小</th></tr>
<tr><td><span class="ic i-folder"></span> 报价</td><td>2026/12/20 9:30</td><td>文件夹</td><td></td></tr>
<tr><td><span class="ic i-excel"></span> 2026年客户名单.xlsx</td><td>2026/12/22 10:12</td><td>Microsoft Excel 工作表</td><td>86 KB</td></tr>
<tr><td colspan="4" style="height:150px;position:relative"><div class="menu abs" style="left:60px;top:-60px;width:200px">
<div class="mi">√ 名称</div><div class="mi hl-o">　 状态</div><div class="mi">√ 修改日期</div><div class="mi">√ 类型</div><div class="mi">√ 大小</div><div class="sep"></div><div class="mi">其他…</div></div></td></tr>''',
  status='2 个项目')
W('ch16-08-找回状态列', ex2, note='在列标题（红框，例如「名称」）上点右键，在菜单里点「状态」（橙框），让它前面出现勾。')
