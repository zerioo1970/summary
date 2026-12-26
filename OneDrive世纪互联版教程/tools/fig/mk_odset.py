#!/usr/bin/env python3
# 第 18–22 章共用的示意图片段：OneDrive 设置窗口、云朵弹出窗口、资源管理器、开关和复选框。
# 不改 mk.py / common.css；额外样式写在每个 HTML 自己的 <style> 里。
import os
HERE = os.path.dirname(os.path.abspath(__file__))
STYLE = '''<style>
.sw { width: 780px; }
.sw .sbody { display: flex; min-height: 380px; }
.sw .snav { width: 190px; background: #f7f7f7; border-right: 1px solid #e5e5e5; padding: 10px 8px; }
.sw .snav .ni { padding: 8px 10px; border-radius: 6px; display: flex; gap: 10px; align-items: center; margin-bottom: 2px; }
.sw .snav .ni.on { background: #e5eef8; font-weight: 600; box-shadow: inset 3px 0 0 #0f6cbd; }
.sw .smain { flex: 1; padding: 16px 22px; }
.sw .smain h3 { margin: 0 0 12px; font-size: 20px; font-weight: 600; }
.sw .blk { border: 1px solid #e5e5e5; border-radius: 6px; padding: 10px 14px; margin-bottom: 8px; background: #fff; display: flex; align-items: center; gap: 12px; }
.sw .blk .tx { flex: 1; }
.sw .blk .sub { color: #666; font-size: 12px; }
.sw .sec { font-weight: 600; margin: 14px 0 6px; }
.tg { display: inline-block; width: 40px; height: 20px; border-radius: 10px; background: #0f6cbd; position: relative; vertical-align: middle; flex: none; }
.tg::after { content: ""; position: absolute; top: 4px; left: 24px; width: 12px; height: 12px; border-radius: 50%; background: #fff; }
.tg.off { background: #fff; border: 1px solid #666; }
.tg.off::after { left: 4px; top: 3px; background: #444; }
.tg.dis { background: #c8c8c8; }
.tg.dis.off { background: #f0f0f0; border-color: #bbb; }
.tg.dis.off::after { background: #bbb; }
.tgl { font-size: 12px; color: #444; margin-left: 6px; }
.cb { display: inline-flex; width: 16px; height: 16px; border: 1px solid #555; border-radius: 3px; background: #fff; vertical-align: middle; align-items: center; justify-content: center; font-size: 12px; color: #fff; flex: none; }
.cb.on { background: #0f6cbd; border-color: #0f6cbd; }
.cb.part { background: #fff; }
.cb.part::after { content: ""; width: 8px; height: 8px; background: #0f6cbd; }
.rb { display: inline-block; width: 14px; height: 14px; border: 1px solid #555; border-radius: 50%; vertical-align: middle; position: relative; flex: none; }
.rb.on::after { content: ""; position: absolute; left: 3px; top: 3px; width: 6px; height: 6px; border-radius: 50%; background: #0f6cbd; }
.lnk { color: #0f6cbd; }
.dis { color: #a0a0a0; }
.desk { width: 640px; height: 330px; background: linear-gradient(160deg,#2b5f9e,#6fa3d8); border-radius: 8px; position: relative; padding: 14px; }
.desk .di { width: 84px; display: inline-flex; flex-direction: column; align-items: center; color: #fff; font-size: 12px; margin: 6px; text-align: center; position: relative; text-shadow: 0 1px 2px rgba(0,0,0,.6); }
.desk .di .ic.xl { background-color: transparent; }
.desk .di .ov { position: absolute; left: 14px; top: 30px; width: 18px; height: 18px; background-color: #fff; border-radius: 50%; }
.ex .tree .n.l3 { padding-left: 60px; }
.i-short { background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 20 16'%3E%3Cpath d='M1 2.5A1.5 1.5 0 0 1 2.5 1h5l2 2h8A1.5 1.5 0 0 1 19 4.5v9a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 1 13.5z' fill='%23f2c94c'/%3E%3Cpath d='M1 5h18v8.5a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 1 13.5z' fill='%23f7d774'/%3E%3Crect x='1' y='9' width='7' height='7' rx='1' fill='white' stroke='%23555' stroke-width='.8'/%3E%3Cpath d='M3 14l3.5-3.5M4 10.5h2.5V13' fill='none' stroke='%230f6cbd' stroke-width='1.2'/%3E%3C/svg%3E"); }
.i-org { background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16'%3E%3Crect x='3' y='1' width='10' height='14' fill='%2394a3b8'/%3E%3Cg fill='white'%3E%3Crect x='5' y='3' width='2' height='2'/%3E%3Crect x='9' y='3' width='2' height='2'/%3E%3Crect x='5' y='7' width='2' height='2'/%3E%3Crect x='9' y='7' width='2' height='2'/%3E%3Crect x='7' y='11' width='2' height='4'/%3E%3C/g%3E%3C/svg%3E"); }
.sp .shdr { height: 44px; background: #fff; border-bottom: 1px solid #e1e1e1; display: flex; align-items: center; gap: 12px; padding: 0 14px; }
.sp .shdr .waffle { width: 16px; height: 16px; background-image: radial-gradient(#333 1.5px, transparent 1.7px); background-size: 5.3px 5.3px; }
.sp .stitle { display: flex; align-items: center; gap: 12px; padding: 14px 20px; }
.sp .stitle .logo { width: 40px; height: 40px; border-radius: 6px; background: #038387; color: #fff; display: flex; align-items: center; justify-content: center; font-weight: 700; }
.sp .cmd { display: flex; gap: 16px; padding: 8px 20px; border-top: 1px solid #edebe9; border-bottom: 1px solid #edebe9; align-items: center; font-size: 13px; }
.sp table { width: 100%; border-collapse: collapse; font-size: 13px; }
.sp th { text-align: left; font-weight: 400; color: #605e5c; padding: 8px 20px; border-bottom: 1px solid #edebe9; font-size: 12px; }
.sp td { padding: 8px 20px; border-bottom: 1px solid #f3f2f1; }
</style>
'''
HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'


def write(name, body, ui=True, note='', gray=False):
    cls = 'fig ui' if ui else ('fig gray' if gray else 'fig')
    n = f'<div class="note" style="margin-top:10px;width:0;min-width:100%">{note}</div>' if note else ''
    with open(os.path.join(HERE, 'src', name + '.html'), 'w', encoding='utf-8') as f:
        f.write(HEAD + STYLE + f'<div class="{cls}">\n{body}\n{n}</div></body></html>\n')


NAV = [('sync', '同步和备份', 'i-st-sync'), ('acct', '帐户', 'i-person'),
       ('note', '通知', 'i-warn'), ('about', '关于', 'i-file')]


def settings(tab, content, width=780, extra=''):
    """OneDrive 设置窗口。tab 取 sync / acct / note / about。"""
    nav = ''.join(f'<div class="ni{" on" if k == tab else ""}"><span class="ic {ic}"></span>{t}</div>' for k, t, ic in NAV)
    return f'''<div class="win sw" style="width:{width}px;position:relative">
  <div class="tb"><div class="t"><span class="ic i-od-blue"></span>OneDrive 设置</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="sbody">
    <div class="snav">
      <div style="padding:4px 10px 12px;font-size:12px;color:#555"><span class="ic i-od-blue"></span> 示例科技<br>zhangsan@sample.com.cn</div>
      {nav}
    </div>
    <div class="smain">{content}</div>
  </div>{extra}
</div>'''


def flyout(body_rows='', status='你的文件已同步', status_icon='i-st-ok', gear_hl='', extra='', head_extra=''):
    """点任务栏云朵后弹出的窗口。"""
    return f'''<div class="flyout" style="position:relative">
  <div class="fh"><span class="ic i-od-blue"></span><span class="nm">示例科技</span>{head_extra}<span class="ic i-gear {gear_hl}"></span></div>
  <div class="status"><span class="ic {status_icon}"></span><span>{status}</span></div>
  {body_rows}
  <div class="ff"><span>打开文件夹</span><span>在线查看</span><span>回收站</span></div>{extra}
</div>'''


def gear_menu(hl=None, items=None, style='', sub=''):
    """齿轮（帮助和设置）菜单。hl 是要红框标出的菜单项文字。"""
    items = items or ['设置', '暂停同步', '|', '在线查看', '回收站', '|', '获取帮助', '退出 OneDrive']
    out = []
    for it in items:
        if it == '|':
            out.append('<div class="sep"></div>')
        else:
            arrow = '<span class="k">›</span>' if it == '暂停同步' else ''
            cls = ' hl' if it == hl else ''
            out.append(f'<div class="mi{cls}">{it}{arrow}</div>')
    return f'<div class="menu abs" style="{style}">{"".join(out)}</div>{sub}'


def explorer(title, path, tree, rows, width=860, status='', head='<tr><th>名称</th><th>状态</th><th>修改日期</th><th>类型</th></tr>', extra=''):
    return f'''<div class="win ex" style="width:{width}px;position:relative">
  <div class="tb"><div class="t"><span class="ic i-folder"></span>{title}</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">{path}</div><div class="srch">搜索</div></div>
  <div class="main">
    <div class="tree">{tree}</div>
    <div class="list"><table>{head}{rows}</table></div>
  </div>
  <div class="statusbar">{status}</div>{extra}
</div>'''


def n(text, icon='i-folder', lv=0, cls=''):
    l = f' l{lv}' if lv else ''
    return f'<div class="n{l} {cls}"><span class="ic {icon}"></span>{text}</div>'


def r(name, icon='i-folder', st='i-st-ok', date='2026/12/20 9:30', typ='文件夹', cls=''):
    sti = f'<span class="ic {st}"></span>' if st else ''
    return f'<tr class="{cls}"><td><span class="ic {icon}"></span> {name}</td><td>{sti}</td><td>{date}</td><td>{typ}</td></tr>'
