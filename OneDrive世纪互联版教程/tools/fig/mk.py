#!/usr/bin/env python3
# 生成重复结构多的示意图：浏览器 + 世纪互联登录卡片。
# 用法：在 mk_*.py 里 import mk，调用 mk.login(文件名, 地址, 卡片内容HTML, 说明)
import os
HERE = os.path.dirname(os.path.abspath(__file__))
HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'
def browser(url, title, page_html, width=760, tabicon=''):
    return f'''<div class="browser" style="width:{width}px">
  <div class="tabs"><div class="tab">{tabicon}{title}</div></div>
  <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr"><span class="lock"></span><span class="u">{url}</span></div></div>
  <div class="page">{page_html}</div>
</div>'''
def login_card(inner):
    return f'''<div class="login-bg"><div class="login-card">
<div class="logo"><span class="ms-logo"><i></i><i></i><i></i><i></i></span>Microsoft</div>
{inner}
</div></div>'''
def write(name, body, ui=True, note=''):
    cls = 'fig ui' if ui else 'fig'
    n = f'<div class="note" style="margin-top:10px;width:0;min-width:100%">{note}</div>' if note else ''
    with open(os.path.join(HERE, 'src', name + '.html'), 'w', encoding='utf-8') as f:
        f.write(HEAD + f'<div class="{cls}">\n{body}\n{n}</div></body></html>\n')
