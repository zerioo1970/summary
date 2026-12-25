#!/usr/bin/env python3
# 第 10–13 章示意图共用的界面片段：开始菜单、Word 后台视图、Windows 设置、OneDrive 设置、资源管理器、任务栏。
# 只被 mk_ch10.py … mk_ch13.py 引用，不改 mk.py。
from mk import *

STYLE = '''<style>
.fig{width:min-content}
.sm{width:640px;background:#f3f3f3;border:1px solid #cfcfcf;border-radius:8px;box-shadow:0 8px 24px rgba(0,0,0,.18);padding:22px 26px;font-size:13px}
.sm .sbox{height:34px;border-radius:17px;background:#fff;border:1px solid #d5d5d5;display:flex;align-items:center;padding:0 14px;color:#777;margin-bottom:18px}
.sm .hd{display:flex;justify-content:space-between;font-weight:600;margin:6px 4px 10px}
.sm .hd .b{font-weight:400;font-size:12px;background:#fff;border:1px solid #ddd;border-radius:4px;padding:1px 8px}
.sm .grid6{display:grid;grid-template-columns:repeat(6,1fr);gap:10px 6px}
.sm .app{display:flex;flex-direction:column;align-items:center;gap:6px;padding:6px 2px;border-radius:6px;text-align:center;font-size:12px}
.sm .app .ic{width:32px;height:32px}
.sm .res{display:flex;gap:14px}
.sm .best{width:250px;background:#fff;border-radius:8px;padding:12px}
.sm .rgt{flex:1;background:#fff;border-radius:8px;padding:18px;display:flex;flex-direction:column;align-items:center;gap:8px}
.bs{display:flex;width:900px;min-height:440px;font-size:13px}
.bs .nav{width:170px;background:#185abd;color:#fff;padding:10px 0;display:flex;flex-direction:column}
.bs .nav.x{background:#107c41}
.bs .nav div{padding:8px 20px}
.bs .nav .on{background:rgba(255,255,255,.22)}
.bs .nav .sp{flex:1}
.bs .main{flex:1;padding:22px 30px;background:#fff}
.bs h2{font-size:26px;font-weight:400;margin:0 0 16px}
.bs .cols{display:flex;gap:30px}
.bs .col{flex:1}
.bs .lbl{font-size:14px;font-weight:600;margin:14px 0 8px}
.bs .lnk{color:#185abd;margin:4px 0}
.bs .tile{display:inline-flex;flex-direction:column;align-items:center;justify-content:center;width:84px;height:72px;border:1px solid #ccc;border-radius:4px;font-size:12px;gap:4px;margin-right:6px;vertical-align:top;text-align:center}
.av{width:44px;height:44px;border-radius:50%;background:#c7e0f4;color:#0f548c;display:inline-flex;align-items:center;justify-content:center;font-weight:700;flex:none}
.av.s{width:28px;height:28px;font-size:11px}
.av.p{background:#ffe1c4;color:#8a4b00}
.st{display:flex;width:880px;min-height:400px;font-size:13px;background:#f3f3f3}
.st .nav{width:240px;padding:12px 10px}
.st .me{display:flex;gap:10px;align-items:center;padding:6px 8px 14px}
.st .nav .it{padding:7px 12px;border-radius:4px;display:flex;gap:10px;align-items:center}
.st .nav .it.on{background:#e5e5e5;font-weight:600}
.st .body{flex:1;padding:16px 24px}
.st .crumb{font-size:24px;font-weight:600;margin-bottom:14px}
.st .blk{background:#fff;border:1px solid #e5e5e5;border-radius:6px;padding:12px 16px;margin-bottom:6px;display:flex;align-items:center;gap:12px}
.st .blk .t{flex:1}
.odw{width:780px}
.odw .wrap{display:flex;min-height:360px;font-size:13px}
.odw .l{width:180px;background:#f7f7f7;padding:12px 0}
.odw .l div{padding:8px 16px}
.odw .l .on{background:#e6e6e6;border-left:3px solid #0f6cbd;font-weight:600}
.odw .r{flex:1;padding:18px 22px}
.odw h3{font-size:20px;font-weight:600;margin:0 0 14px}
.tg{display:inline-block;width:40px;height:20px;border-radius:10px;background:#0f6cbd;position:relative;vertical-align:middle;flex:none}
.tg::after{content:"";position:absolute;right:3px;top:3px;width:14px;height:14px;border-radius:50%;background:#fff}
.tg.off{background:#fff;border:1px solid #555}
.tg.off::after{left:3px;right:auto;top:2px;background:#555}
.tbx{display:flex;align-items:center;gap:6px}
.wtitle{height:34px;display:flex;align-items:center;gap:10px;padding:0 12px;font-size:12px;color:#fff}
.wtitle .sp{flex:1}
.chk{display:inline-block;width:14px;height:14px;border:1px solid #333;vertical-align:middle;margin-right:6px;position:relative;background:#fff}
.chk.on{background:#0067b8;border-color:#0067b8}
.chk.on::after{content:"";position:absolute;left:4px;top:1px;width:4px;height:8px;border:solid #fff;border-width:0 2px 2px 0;transform:rotate(45deg)}
</style>'''

def W(name, body, ui=True, note=''):
    write(name, STYLE + body, ui=ui, note=note)

def win(title, inner, width=None, icon=''):
    w = f' style="width:{width}px"' if width else ''
    return f'''<div class="win"{w}>
  <div class="tb"><div class="t">{icon}{title}</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="body">{inner}</div></div>'''

def backstage(right, active='帐户', app='Word', file='文档1'):
    items = ['主页', '新建', '打开', '', '信息', '保存', '另存为', '打印', '共享', '导出', '关闭']
    nav = '<div style="padding:8px 20px 14px">←</div>'
    for it in items:
        if not it:
            nav += '<div style="height:8px"></div>'; continue
        nav += f'<div class="{"on" if it == active else ""}">{it}</div>'
    nav += '<div class="sp"></div>'
    for it in ['帐户', '反馈', '选项']:
        nav += f'<div class="{"on" if it == active else ""}">{it}</div>'
    cls = 'nav x' if app == 'Excel' else 'nav'
    color = '#107c41' if app == 'Excel' else '#185abd'
    return f'''<div class="win" style="width:902px">
  <div class="wtitle" style="background:{color}"><span>{file} - {app}</span><span class="sp"></span><span>—</span><span>□</span><span>×</span></div>
  <div class="bs"><div class="{cls}">{nav}</div><div class="main">{right}</div></div></div>'''

def settings(sel, crumb, content, who='张三', mail='zhangsan@sample.com.cn'):
    items = [('主页', ''), ('系统', ''), ('蓝牙和其他设备', ''), ('网络和 Internet', ''), ('个性化', ''), ('应用', ''), ('帐户', ''), ('时间和语言', ''), ('Windows 更新', '')]
    nav = f'<div class="me"><span class="av">{who[:2]}</span><div><b>{who}</b><div class="small">{mail}</div></div></div>'
    nav += '<div style="background:#fff;border:1px solid #ddd;border-radius:4px;padding:5px 10px;color:#888;margin:0 4px 10px">查找设置</div>'
    for it, _ in items:
        nav += f'<div class="it{" on" if it == sel else ""}">{it}</div>'
    return f'''<div class="win" style="width:882px">
  <div class="tb"><div class="t">设置</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="st"><div class="nav">{nav}</div><div class="body"><div class="crumb">{crumb}</div>{content}</div></div></div>'''

def odset(tab, content, title='OneDrive 设置', icon='i-od-blue'):
    left = ''.join(f'<div class="{"on" if t == tab else ""}">{t}</div>' for t in ['同步和备份', '帐户', '通知', '关于'])
    return f'''<div class="win odw">
  <div class="tb"><div class="t"><span class="ic {icon}"></span>{title}</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="wrap"><div class="l">{left}</div><div class="r">{content}</div></div></div>'''

def explorer(title, path, tree, rows, width=860, status=''):
    t = ''.join(tree)
    r = ''.join(rows)
    sb = f'<div class="statusbar">{status}</div>' if status else ''
    return f'''<div class="win ex" style="width:{width}px">
  <div class="tb"><div class="t"><span class="ic i-folder"></span>{title}</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">{path}</div><div class="srch">搜索</div></div>
  <div class="main"><div class="tree">{t}</div><div class="list"><table>{r}</table></div></div>{sb}
</div>'''

def node(icon, text, cls='', extra=''):
    return f'<div class="n {cls}"{extra}><span class="ic {icon}"></span>{text}</div>'

def taskbar(tray, width=640):
    return f'''<div class="taskbar" style="width:{width}px">
  <div class="center"><i class="start"></i><i></i><i></i><i></i></div>
  <div class="tray">{tray}</div>
  <div class="clock">9:30<br>2026/12/21</div></div>'''

def toggle(on=True):
    return f'<span class="tg{"" if on else " off"}"></span>'
