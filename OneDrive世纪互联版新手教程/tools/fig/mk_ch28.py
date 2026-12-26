#!/usr/bin/env python3
# 第 28 章示意图：Office 里保存到 OneDrive 和多人同时编辑
from mk_ch10_13_ui import *
import mk_ch10_13_ui as _u
_W = W
def W(name, body, ui=True, note=''):
    _W(name, '<style>.tg.w{background:#fff}.tg.w::after{background:#185abd}.tg.wx::after{background:#107c41}</style>' + body, ui=ui, note=note)

# 01 另存为
right = '''<h2>另存为</h2>
<div class="cols"><div class="col" style="max-width:300px">
 <div class="lbl">最近</div>
 <div class="hl" style="display:flex;gap:10px;align-items:center;padding:8px;background:#e1effa"><span class="ic lg i-od-blue"></span><div><b>OneDrive - 示例科技</b><div class="small">zhangsan@sample.com.cn</div></div></div>
 <div style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-sp"></span><div><b>站点 - 示例科技</b><div class="small">zhangsan@sample.com.cn</div></div></div>
 <div style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-pc"></span><div>这台电脑</div></div>
 <div style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-folder"></span><div>浏览</div></div>
</div><div class="col">
 <div class="small muted">OneDrive - 示例科技</div>
 <div style="border:1px solid #888;padding:5px 8px;margin:8px 0">周报-第52周</div>
 <div style="border:1px solid #888;padding:5px 8px;width:220px;margin-bottom:10px">Word 文档 (*.docx) <span style="font-size:10px">▼</span></div>
 <span class="btn p hl-o">保存</span>
 <div style="margin-top:14px;line-height:2.2"><div><span class="ic i-folder"></span> 报价</div><div class="hl-b" style="display:inline-block;padding:0 6px"><span class="ic i-folder"></span> 周报</div><div><span class="ic i-folder"></span> 项目资料</div></div>
</div></div>'''
W('ch28-01-另存为到OneDrive', backstage(right, active='另存为', file='周报-第52周'),
  note='文件 → 另存为：红框选「OneDrive - 示例科技」，蓝色虚线框双击要放的文件夹，最后点橙框「保存」。「站点 - 示例科技」是团队的 SharePoint（第 20 章）。')

# 02 自动保存开关的几种样子
def bar(app_color, sw, title, extra=''):
    return f'''<div class="wtitle" style="background:{app_color};border-radius:6px;margin:6px 0">{sw}<span>{title}</span><span class="sp"></span>{extra}<span>—</span><span>□</span><span>×</span></div>'''
on = '<span class="tbx">自动保存 <span class="tg w"></span><span style="font-weight:700">开</span></span>'
off = '<span class="tbx">自动保存 <span class="tg off" style="background:transparent;border-color:#fff"></span>关</span>'
gray = '<span class="tbx" style="opacity:.55">自动保存 <span class="tg off" style="background:transparent;border-color:#fff"></span>关</span>'
W('ch28-02-自动保存开关', f'''<div style="width:760px">
<div class="small"><b>① 文件在 OneDrive 里：开关是「开」</b>，修改自动存到云上</div>{bar('#185abd', on, '周报-第52周 · 已保存到 OneDrive - 示例科技')}
<div class="small" style="margin-top:12px"><b>② 开关是「关」</b>：文件在 OneDrive 里但被关掉了，点一下就打开；文件在本机（桌面、D 盘），点一下会先要求上传到 OneDrive</div>{bar('#185abd', off, '周报-第52周 · 已保存')}
<div class="small" style="margin-top:12px"><b>③ 开关是灰的、点不动</b>：Office 没登录工作账号、旧格式 .doc/.xls、从邮件附件直接打开</div>{bar('#185abd', gray, '周报-第52周 - Word')}
</div>''', note='看 Word、Excel 窗口左上角。开关是灰的，按本章常见问题 1 处理。标题栏的文字以实际为准。')

# 03 本地文件点自动保存
W('ch28-03-本地文件打开自动保存', '''<div style="position:relative;width:720px;height:330px;background:#f3f3f3;border:1px solid #ccc;border-radius:8px">
<div class="wtitle" style="background:#185abd;border-radius:8px 8px 0 0"><span class="tbx hl" style="padding:0 4px">自动保存 <span class="tg off" style="background:transparent;border-color:#fff"></span></span><span>报价说明 - Word</span><span class="sp"></span><span>—</span><span>□</span><span>×</span></div>
<div class="dlg abs" style="left:110px;top:60px;width:500px">
<h4>你希望将文件保存在何处?</h4>
<div class="small" style="margin-bottom:10px">若要打开自动保存，请将文件上传到 OneDrive 或 SharePoint。</div>
<div class="hl-o" style="display:flex;gap:10px;align-items:center;padding:8px;background:#e1effa;border-radius:4px"><span class="ic lg i-od-blue"></span><div><b>OneDrive - 示例科技</b><div class="small">zhangsan@sample.com.cn</div></div></div>
<div style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-sp"></span><div>站点 - 示例科技</div></div>
<div class="btns"><span class="btn">取消</span></div></div></div>''',
  note='本机上的文件点自动保存开关（红框），Word 会问你要把文件放到哪里。选「OneDrive - 示例科技」（橙框），文件会被上传，之后自动保存才能打开。提示文字以实际为准。')

# 04 保存副本
right = '''<h2>保存副本</h2>
<div class="small" style="margin-bottom:12px">自动保存打开时，「另存为」变成「保存副本」：另存一份新文件，原文件不受影响。</div>
<div class="cols"><div class="col" style="max-width:300px">
 <div style="display:flex;gap:10px;align-items:center;padding:8px;background:#e1effa"><span class="ic lg i-od-blue"></span><div><b>OneDrive - 示例科技</b></div></div>
 <div style="display:flex;gap:10px;align-items:center;padding:8px"><span class="ic lg i-pc"></span><div>这台电脑</div></div></div>
<div class="col"><div style="border:1px solid #888;padding:5px 8px;margin-bottom:10px" class="hl-o">报价单-华东-2027年1月</div><span class="btn p">保存</span></div></div>'''
W('ch28-04-保存副本', backstage(right, active='保存副本', app='Excel', file='报价单-华东').replace('<div class="">另存为</div>', '<div class="on hl">保存副本</div>').replace('<div class="on">保存副本</div>', ''),
  note='文件 → 保存副本（红框）。先保存副本、起一个新名字（橙框），再在新文件上修改，原来的文件就不会被改掉。')

# 05 Word 多人编辑
W('ch28-05-Word多人同时编辑', '''<div class="win" style="width:820px">
 <div class="wtitle" style="background:#185abd"><span class="tbx">自动保存 <span class="tg w"></span></span><span>项目方案 · 已保存</span><span class="sp"></span>
  <span class="hl" style="display:flex;gap:4px;padding:2px 6px;border-radius:12px"><span class="av s">张三</span><span class="av s p">李四</span></span><span>共享</span><span>—</span><span>□</span><span>×</span></div>
 <div style="height:40px;background:#f3f3f3;border-bottom:1px solid #ddd;display:flex;gap:20px;align-items:center;padding:0 16px;font-size:13px"><span>文件</span><span>开始</span><span>插入</span><span>审阅</span><span>视图</span></div>
 <div style="background:#e9e9e9;padding:16px 0;display:flex;justify-content:center"><div style="width:560px;background:#fff;padding:24px 30px;line-height:2;font-size:14px;box-shadow:0 1px 4px rgba(0,0,0,.2)">
  <b>一、项目背景</b><br>华东区三家医院计划在 2027 年更新超声设备……<br>
  <b>二、报价方案</b><br>主机 B 两台，探头 A 五支，<span style="position:relative;border-left:2px solid #c43e1c"><span class="hl-o" style="position:absolute;left:-2px;top:-22px;background:#c43e1c;color:#fff;font-size:11px;padding:0 4px;white-space:nowrap">李四</span></span>含三年保修……
 </div></div></div>''', note='红框：右上角显示正在打开这个文件的人。橙框：李四正在编辑的位置会显示他的名字和颜色。你们可以同时改不同的段落。')

# 06 Excel 多人编辑
W('ch28-06-Excel多人同时编辑', '''<div class="win" style="width:760px">
 <div class="wtitle" style="background:#107c41"><span class="tbx">自动保存 <span class="tg w"></span></span><span>销售部报价汇总 · 已保存</span><span class="sp"></span><span style="display:flex;gap:4px"><span class="av s">张三</span><span class="av s p">李四</span></span><span>—</span><span>□</span><span>×</span></div>
 <div style="padding:12px;background:#fff"><table class="grid" style="width:100%">
 <tr><th></th><th>A</th><th>B</th><th>C</th><th>D</th></tr>
 <tr><th>1</th><td>产品</td><td>单价</td><td>数量</td><td>金额</td></tr>
 <tr><th>2</th><td>探头 A</td><td style="outline:3px solid #0f6cbd;outline-offset:-3px">12,000</td><td>5</td><td>60,000</td></tr>
 <tr><th>3</th><td>主机 B</td><td>85,000</td><td style="outline:3px solid #c43e1c;outline-offset:-3px;position:relative">2<span style="position:absolute;right:0;top:-18px;background:#c43e1c;color:#fff;font-size:11px;padding:0 4px">李四</span></td><td>170,000</td></tr>
 </table></div></div>''', note='蓝框是你选中的单元格，橙红色框是李四正在编辑的单元格，上面有他的名字。不要两个人同时改同一个单元格。')

# 07 版本历史侧栏
W('ch28-07-看修改人和修改时间', '''<div class="win" style="width:820px">
 <div class="wtitle" style="background:#185abd"><span>项目方案 · 已保存</span><span class="sp"></span><span>—</span><span>□</span><span>×</span></div>
 <div style="display:flex;min-height:260px">
  <div style="flex:1;background:#e9e9e9;display:flex;justify-content:center;padding:16px"><div style="width:380px;background:#fff"></div></div>
  <div class="hl" style="width:280px;background:#fff;border-left:1px solid #ddd;padding:14px;font-size:13px;line-height:1.8">
   <b style="font-size:15px">版本历史</b>
   <div class="small muted" style="margin:6px 0">今天</div>
   <div>14:20　<b>李四</b><div class="small" style="color:#0067b8">打开版本</div></div>
   <div>11:05　<b>张三</b><div class="small" style="color:#0067b8">打开版本</div></div>
   <div class="small muted" style="margin:6px 0">昨天</div>
   <div>17:42　<b>王五</b><div class="small" style="color:#0067b8">打开版本</div></div>
  </div></div></div>''', note='文件 → 信息 → 版本历史，右侧列出每次保存的时间和保存人。点「打开版本」可以单独查看那一版（第 9 章）。')
