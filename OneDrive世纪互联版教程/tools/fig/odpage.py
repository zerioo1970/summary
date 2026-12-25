#!/usr/bin/env python3
# 第05–09章共用：拼出 OneDrive 网页版的页面（浏览器 + 顶栏 + 左侧导航 + 命令栏 + 文件列表）。
# 只新增，不修改 mk.py / common.css。用法：from odpage import *
from mk import browser, write

URL = 'https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/...'
NAV = ['主页', '我的文件', '共享', '收藏夹', '回收站']

# 常用行：(图标类, 名称, 修改时间, 修改者, 大小, 共享)
ROWS = {
    '报价': ('i-folder', '报价', '12月20日', '张三', '3 个项目', '专用'),
    '周报': ('i-folder', '周报', '12月19日', '张三', '8 个项目', '专用'),
    '项目资料': ('i-folder', '项目资料', '12月15日', '张三', '12 个项目', '专用'),
    '客户名单': ('i-excel', '2026年客户名单.xlsx', '12月22日', '张三', '86 KB', '已共享'),
    '产品介绍': ('i-word', '产品介绍.docx', '12月18日', '张三', '1.2 MB', '专用'),
    '合同模板': ('i-pdf', '合同模板.pdf', '12月10日', '张三', '420 KB', '专用'),
    '报价单': ('i-excel', '报价单.xlsx', '12月21日', '张三', '35 KB', '专用'),
}

def chk(on):
    """列表左侧的圆圈复选框。on=True 显示已勾选。"""
    if on:
        return '<span style="display:inline-flex;width:16px;height:16px;border-radius:50%;background:#0f6cbd;color:#fff;font-size:11px;align-items:center;justify-content:center">√</span>'
    return '<span style="display:inline-block;width:16px;height:16px;border-radius:50%;border:1px solid #8a8886"></span>'

def rows(keys, sel=(), check=False, cls=None, cols=('time', 'who', 'size', 'share')):
    """keys: ROWS 的键或元组；sel: 选中的键；cls: {键: 额外 class}，例如 {'报价': 'hl'}"""
    cls = cls or {}
    out = []
    for k in keys:
        r = ROWS[k] if isinstance(k, str) else k
        name = r[1]
        s = k in sel
        c = f'<td style="width:26px;padding-right:0">{chk(s)}</td>' if check else ''
        extra = cls.get(k, '')
        cells = {'time': r[2], 'who': r[3], 'size': r[4], 'share': r[5]}
        tail = ''.join(f'<td>{cells[x]}</td>' for x in cols)
        out.append(f'<tr class="{"sel" if s else ""}">{c}<td><div class="namecell {extra}"><span class="ic {r[0]}"></span>{name}</div></td>{tail}</tr>')
    return '\n'.join(out)

def head(check=False, cols=('time', 'who', 'size', 'share'), sel_all=False):
    names = {'time': '修改时间', 'who': '修改者', 'size': '文件大小', 'share': '共享'}
    c = f'<th style="width:26px;padding-right:0">{chk(sel_all) if check else ""}</th>' if check else ''
    return f'<tr>{c}<th>名称</th>' + ''.join(f'<th>{names[x]}</th>' for x in cols) + '</tr>'

def od(cmd, crumb, table, active='我的文件', overlay='', pane='', width=940, url=URL,
       tab='我的文件 - OneDrive', body_h=330, nav=None):
    """cmd: 命令栏里的 HTML；table: <tr> 行；overlay: 绝对定位的菜单/对话框（相对于右侧内容区）"""
    nav = nav or NAV
    items = ''.join(f'<div class="it{" on" if n == active else ""}">{n}</div>' for n in nav)
    pane_html = f'<div class="pane">{pane}</div>' if pane else ''
    page = f'''<div class="page od" style="width:{width - 2}px">
    <div class="hdr"><span class="waffle"></span><span class="app">OneDrive</span><div class="search">搜索</div><span class="ic i-gear w"></span><div class="me">张三</div></div>
    <div class="main" style="min-height:{body_h}px">
      <div class="left">
        <div class="who">张三</div>{items}
        <div class="sec">浏览文件来源</div><div class="it"><span class="ic i-sp"></span>销售部</div>
      </div>
      <div class="right" style="display:flex">
       <div style="flex:1;position:relative">
        <div class="cmd">{cmd}</div>
        <div class="crumb">{crumb}</div>
        <table class="files">{table}</table>
        {overlay}
       </div>{pane_html}
      </div>
    </div>
  </div>'''
    return browser(url, tab, page, width=width, tabicon='<span class="ic i-od-blue"></span>')

def menu(items, style=''):
    """items: 列表，元素为 文字 / ('文字', 'hl' 或 'on') / '-'（分隔线）"""
    out = []
    for it in items:
        if it == '-':
            out.append('<div class="sep"></div>'); continue
        if isinstance(it, tuple):
            t, c = it
            out.append(f'<div class="mi {c}">{t}</div>')
        else:
            out.append(f'<div class="mi">{it}</div>')
    return f'<div class="menu abs" style="{style}">' + ''.join(out) + '</div>'
