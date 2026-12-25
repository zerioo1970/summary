#!/usr/bin/env python3
# 第四部分（第 23–28 章）共用的示意图片段：OneDrive 网页、共享对话框、链接设置。
# 由 mk_ch23.py … mk_ch28.py 调用。只拼 HTML 字符串，不写文件。
from mk import browser

OD_URL = 'https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/...'

def od_page(rows, crumb='我的文件', left_on='我的文件', cmd=None, pane='', overlay='',
            cols=('名称', '修改时间', '修改者', '共享'), width=940, url=OD_URL, title=None, min_h=330):
    """OneDrive 网页版。rows: [(图标类, 名称, [其余列], 是否选中)]"""
    if cmd is None:
        cmd = '<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>'
    items = ['主页', '我的文件', '共享', '收藏夹', '回收站']
    left = ''.join(f'<div class="it{" on" if i == left_on else ""}">{i}</div>' for i in items)
    th = ''.join(f'<th>{c}</th>' for c in cols)
    trs = ''
    for ic, name, rest, sel in rows:
        tds = ''.join(f'<td>{x}</td>' for x in rest)
        sc = ' class="sel"' if sel else ''
        trs += (f'<tr{sc}><td><div class="namecell">'
                f'<span class="ic {ic}"></span>{name}</div></td>{tds}</tr>')
    pane_html = f'<div class="pane">{pane}</div>' if pane else ''
    page = f'''<div class="od" style="width:{width-2}px;position:relative">
  <div class="hdr"><span class="waffle"></span><span class="app">OneDrive</span><div class="search">搜索</div><span class="ic i-gear w"></span><div class="me">张三</div></div>
  <div class="main" style="min-height:{min_h}px">
    <div class="left"><div class="who">张三</div>{left}<div class="sec">浏览文件来源</div><div class="it"><span class="ic i-sp"></span>销售部</div></div>
    <div class="right" style="display:flex"><div style="flex:1">
      <div class="cmd">{cmd}</div>
      <div class="crumb">{crumb}</div>
      <table class="files"><tr>{th}</tr>{trs}</table>
    </div>{pane_html}</div>
  </div>{overlay}
</div>'''
    return browser(url, title or f'{crumb} - OneDrive', page, width=width,
                   tabicon='<span class="ic i-od-blue"></span>')

def chip(name):
    return (f'<span style="display:inline-flex;align-items:center;gap:6px;background:#f0f0f0;border-radius:14px;'
            f'padding:2px 10px 2px 3px;margin-right:6px"><span style="width:22px;height:22px;border-radius:50%;'
            f'background:#c7e0f4;color:#0f548c;font-size:11px;display:inline-flex;align-items:center;'
            f'justify-content:center;font-weight:700">{name[:1]}</span>{name} ×</span>')

def share_dialog(fname, to_html='', perm='可以编辑', msg='', link_text='示例科技 中拥有链接的人员可以编辑',
                 hl_to='', hl_perm='', hl_send='', hl_link='', hl_copy='', hl_gear='', extra='', width=520,
                 shared_with=''):
    """共享对话框（按微软中文帮助里的「共享」窗口文字画）。hl_* 填 'hl' / 'hl-o' / ''。"""
    to = to_html or '<span class="muted">姓名、组或电子邮件</span>'
    m = msg or '<span class="muted">消息...</span>'
    sw = f'<div class="small" style="margin-top:10px">{shared_with}</div>' if shared_with else ''
    return f'''<div class="dlg" style="width:{width}px;padding:18px 22px">
  <div style="display:flex;align-items:center;gap:10px"><h4 style="flex:1;margin:0">共享“{fname}”</h4><span class="ic i-gear {hl_gear}"></span><span style="font-size:18px">×</span></div>
  <div style="display:flex;gap:8px;margin-top:14px">
    <div class="{hl_to}" style="flex:1;border:1px solid #8a8a8a;border-radius:4px;padding:5px 8px;min-height:34px">{to}</div>
    <div class="{hl_perm}" style="border:1px solid #8a8a8a;border-radius:4px;padding:5px 10px;white-space:nowrap">{perm} <span style="font-size:10px">▼</span></div>
  </div>
  <div style="border:1px solid #c8c8c8;border-radius:4px;padding:6px 8px;margin-top:10px;height:56px">{m}</div>
  <div style="display:flex;justify-content:flex-end;margin-top:12px"><span class="btn p {hl_send}">发送</span></div>{extra}
  <div style="border-top:1px solid #e5e5e5;margin-top:16px;padding-top:12px">
    <div style="font-weight:600;margin-bottom:8px">复制链接</div>
    <div style="display:flex;gap:8px;align-items:center">
      <div class="{hl_link}" style="flex:1;border:1px solid #c8c8c8;border-radius:4px;padding:5px 8px;color:#0f6cbd">{link_text} <span style="font-size:10px">▼</span></div>
      <span class="btn {hl_copy}">复制</span>
    </div>{sw}
  </div>
</div>'''

def radio(on):
    return '●' if on else '○'

def link_settings(scope='org', allow_edit=True, block_dl=False, expire='', pwd='', gray_anyone=False,
                  hl_scope='', hl_more='', hl_apply='', width=470, scope_note='', show_extra=True):
    """链接设置。scope: anyone / org / existing / specific"""
    opts = [('anyone', '任何人', '收到链接的人都能打开，包括转发给的人'),
            ('org', '示例科技 中拥有链接的人员', '公司同事拿到链接都能打开'),
            ('existing', '已拥有访问权限的人员', '只给已有权限的人发个链接，不改变权限'),
            ('specific', '特定人员', '只有你填写的人能打开')]
    rows = ''
    for k, t, d in opts:
        gray = gray_anyone and k == 'anyone'
        color = '#aaa' if gray else ('#0f6cbd' if k == scope else '#242424')
        fw = ' style="font-weight:600"' if k == scope else ''
        rows += (f'<div style="display:flex;gap:10px;padding:7px 0;color:{color}"><span>{radio(k == scope)}</span>'
                 f'<div><div{fw}>{t}</div>'
                 f'<div class="small" style="color:{"#aaa" if gray else "#666"}">{d}</div></div></div>')
    def cb(on, t, dis=False):
        c = '#aaa' if dis else '#242424'
        box = ('<span style="display:inline-block;width:14px;height:14px;border:1px solid #333;vertical-align:middle;'
               f'background:{"#0f6cbd" if on else "#fff"};color:#fff;font-size:11px;line-height:13px;text-align:center">{"✓" if on else ""}</span>')
        return f'<div style="padding:5px 0;color:{c}">{box} {t}</div>'
    exp = f'<span class="small">到期日期：</span>{expire}' if expire else '<span class="muted">设置到期日期</span>'
    pw = f'<span class="small">密码：</span>{pwd}' if pwd else '<span class="muted">设置密码</span>'
    extra = (f'<div style="display:flex;gap:8px;margin-top:6px"><div style="flex:1;border:1px solid #8a8a8a;border-radius:4px;padding:4px 8px">{exp}</div></div>'
             f'<div style="display:flex;gap:8px;margin-top:6px"><div style="flex:1;border:1px solid #8a8a8a;border-radius:4px;padding:4px 8px">{pw}</div></div>') if show_extra else ''
    sn = f'<div class="note" style="margin-top:6px">{scope_note}</div>' if scope_note else ''
    return f'''<div class="dlg" style="width:{width}px;padding:18px 22px">
  <div style="display:flex;align-items:center"><span style="margin-right:10px">←</span><h4 style="flex:1;margin:0">链接设置</h4><span style="font-size:18px">×</span></div>
  <div class="small" style="margin:10px 0 4px">共享链接对象</div>
  <div class="{hl_scope}" style="padding:2px 6px">{rows}</div>{sn}
  <div class="{hl_more}" style="margin-top:12px;padding:2px 6px">
    <div class="small" style="margin-bottom:4px">其他设置</div>
    {cb(allow_edit, '允许编辑')}
    {cb(block_dl, '阻止下载', dis=allow_edit)}
{extra}
  </div>
  <div class="btns"><span class="btn p {hl_apply}">应用</span><span class="btn">取消</span></div>
</div>'''

def mail(subject, body, frm='张三 &lt;zhangsan@sample.com.cn&gt;', to='李四 &lt;lisi@sample.com.cn&gt;', width=640,
         url='https://partner.outlook.cn/mail/inbox', tab='邮件 - 李四 - Outlook'):
    page = f'''<div style="padding:18px 24px;background:#fff;min-height:260px">
  <div style="font-size:18px;font-weight:600;margin-bottom:8px">{subject}</div>
  <div class="small" style="line-height:1.8">发件人：{frm}<br>收件人：{to}</div>
  <div style="border-top:1px solid #e5e5e5;margin-top:10px;padding-top:14px">{body}</div>
</div>'''
    return browser(url, tab, page, width=width)
