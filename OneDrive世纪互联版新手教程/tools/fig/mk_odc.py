#!/usr/bin/env python3
# OneDrive 客户端（Windows 11）示意图的辅助函数：设置向导、设置窗口、资源管理器、弹出窗口、开关。
# 第 14–17 章的 mk_chNN.py 调用。不修改 mk.py / common.css，额外样式放在 STYLE 里随图输出。
from mk import write, browser, login_card  # noqa: F401  （给 mk_chNN.py 一并导出）

STYLE = '''<style>
.fig>.note{width:0;min-width:100%}
.wz .login-bg{background:#fff;padding:0}
.wz .login-card{text-align:left;box-shadow:none;margin:0 auto}
.wz .btn.p,.btn.p{color:#fff}
.sw{display:inline-block;width:40px;height:20px;border-radius:10px;background:#0f6cbd;position:relative;vertical-align:middle;flex:none}
.sw::after{content:"";position:absolute;right:3px;top:3px;width:14px;height:14px;border-radius:50%;background:#fff}
.sw.off{background:#fff;border:1px solid #666}
.sw.off::after{left:3px;right:auto;top:2px;background:#666}
.sw.dis{background:#c8c8c8;border:none}
.sw.dis::after{background:#f3f3f3}
.set-row{display:flex;align-items:center;gap:12px;padding:10px 14px;background:#fbfbfb;border:1px solid #e5e5e5;border-radius:6px;margin-bottom:6px}
.set-row .tx{flex:1;line-height:1.5}
.set-row .tx .sub{font-size:12px;color:#666}
.set-row.dim .tx{color:#999}
.set-h{font-size:13px;font-weight:600;margin:14px 0 6px;color:#333}
.wz{background:#fff;padding:28px 36px;text-align:center}
.wz h3{margin:6px 0 10px;font-size:22px;font-weight:600}
.wz .p{color:#444;line-height:1.7;font-size:14px}
.wz .in{border:1px solid #888;border-radius:4px;padding:7px 10px;text-align:left;margin:14px auto;width:340px}
.wz .bt{display:flex;justify-content:center;gap:10px;margin-top:16px}
.cb{display:inline-block;width:14px;height:14px;border:1px solid #333;border-radius:2px;vertical-align:middle;position:relative;background:#fff}
.cb.on{background:#0f6cbd;border-color:#0f6cbd}
.cb.on::after{content:"";position:absolute;left:4px;top:1px;width:4px;height:8px;border:solid #fff;border-width:0 2px 2px 0;transform:rotate(45deg)}
.navl{width:190px;background:#f3f3f3;padding:12px 0;flex:none}
.navl .it{padding:9px 18px;display:flex;align-items:center;gap:8px}
.navl .it.on{background:#e3e3e3;border-left:3px solid #0f6cbd;padding-left:15px;font-weight:600}
</style>'''

NAV = ['同步和备份', '帐户', '通知', '关于']


def setup_win(body, width=560, title='Microsoft OneDrive'):
    """OneDrive 设置向导窗口。"""
    return f'''{STYLE}<div class="win" style="width:{width}px">
  <div class="tb"><div class="t"><span class="ic i-od-blue"></span>{title}</div><div class="ctl"><span>—</span><span>×</span></div></div>
  <div class="wz">{body}</div>
</div>'''


def settings_win(active, body, width=800, nav_hl='', height=380):
    """OneDrive 设置窗口：左侧 同步和备份 / 帐户 / 通知 / 关于。nav_hl 给左侧某项加的类（如 hl）。"""
    items = ''
    for n in NAV:
        cls = 'it on' if n == active else 'it'
        extra = f' {nav_hl}' if n == active and nav_hl else ''
        items += f'<div class="{cls}{extra}">{n}</div>'
    return f'''{STYLE}<div class="win" style="width:{width}px">
  <div class="tb"><div class="t"><span class="ic i-od-blue"></span>OneDrive 设置</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div style="display:flex;min-height:{height}px">
    <div class="navl">{items}</div>
    <div style="flex:1;padding:16px 22px">
      <div style="font-size:20px;font-weight:600;margin-bottom:10px">{active}</div>
      {body}
    </div>
  </div>
</div>'''


def row(text, sw='on', sub='', cls='', sw_cls=''):
    """设置窗口里的一行：文字 + 开关。sw 取 on/off/dis，或者传入任意 HTML（按钮等）。"""
    s = sub and f'<div class="sub">{sub}</div>'
    if sw in ('on', 'off', 'dis'):
        ctl = f'<span class="sw {"" if sw == "on" else sw} {sw_cls}"></span>'
    else:
        ctl = sw
    return f'<div class="set-row {cls}"><div class="tx">{text}{s}</div>{ctl}</div>'


def explorer(path, tree, rows, width=860, cols=('名称', '状态', '修改日期', '类型', '大小'), title=None,
             extra='', status='', col_hl=None, height=None):
    """文件资源管理器。tree：[(html, 'on'/'l1'/'')]；rows：[[cell, ...], ...]，行首可用 ('sel', [...]) 标记选中。"""
    t = ''.join(f'<div class="n {c}">{h}</div>' for h, c in tree)
    head = ''.join(f'<th class="{col_hl[1]}">{c}</th>' if col_hl and col_hl[0] == i else f'<th>{c}</th>'
                   for i, c in enumerate(cols))
    body = ''
    for r in rows:
        cls = ''
        if isinstance(r, tuple):
            cls, r = r
        body += f'<tr class="{cls}">' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>'
    title = title or path.split('›')[-1].strip()
    h = f'min-height:{height}px' if height else ''
    st = status or f'{len(rows)} 个项目'
    return f'''{STYLE}<div class="win ex" style="width:{width}px">
  <div class="tb"><div class="t"><span class="ic i-folder"></span>{title}</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">{path}</div><div class="srch">搜索</div></div>
  <div class="ribbon"><span>⊕ 新建</span><span>剪切</span><span>复制</span><span>粘贴</span><span>重命名</span><span>共享</span><span>删除</span></div>
  <div class="main" style="{h}">
    <div class="tree">{t}</div>
    <div class="list" style="position:relative"><table><tr>{head}</tr>{body}</table>{extra}</div>
  </div>
  <div class="statusbar">{st}</div>
</div>'''


def tree_std(on='od', sub=()):
    """常用的资源管理器左侧导航。on：'od' / 'home' / 'pc' 等。sub：OneDrive 下展开的子文件夹名。"""
    n = [('<span class="ic i-folder"></span>主文件夹', 'on' if on == 'home' else ''),
         ('<span class="ic i-od-blue"></span>OneDrive - 示例科技', 'on' if on == 'od' else '')]
    n += [(f'<span class="ic i-folder"></span>{s}', 'l1') for s in sub]
    n += [('<span class="ic i-pc"></span>此电脑', 'on' if on == 'pc' else ''),
          ('<span class="ic i-folder"></span>本地磁盘 (C:)', 'l1')]
    return n


def flyout(body, width=380, status_html=''):
    """点任务栏云朵后弹出的 OneDrive 窗口（活动中心）。"""
    return f'''{STYLE}<div class="flyout" style="width:{width}px">
  <div class="fh"><span class="ic i-od-blue lg"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
  {status_html}
  {body}
</div>'''


def tray(icon='i-od-blue', extra='', tip=''):
    """任务栏右下角（通知区域）。"""
    t = f'<div class="abs note" style="right:90px;bottom:54px;white-space:nowrap">{tip}</div>' if tip else ''
    return f'''<div style="position:relative;width:520px;padding-top:{60 if tip else 0}px">{t}
<div class="taskbar"><div class="center"><i class="start"></i><i></i><i></i></div>
<div class="tray"><span>^</span>{extra}<span class="ic {icon}"></span><span>中</span><span class="clock">10:30<br>2026/12/28</span></div></div></div>'''
