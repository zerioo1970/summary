#!/usr/bin/env python3
# 第 47 章示意图：Office 文件打不开、被锁定、只读
from mk_ch10_13_ui import W

def word(bar, title='报价说明 - Word', color='#185abd', right='<span class="av s">张三</span>'):
    return f'''<div class="win" style="width:820px">
 <div class="wtitle" style="background:{color}"><span>{title}</span><span class="sp"></span>{right}<span>—</span><span>□</span><span>×</span></div>
 <div style="height:36px;background:#f3f3f3;border-bottom:1px solid #ddd;display:flex;gap:20px;align-items:center;padding:0 16px;font-size:13px"><span>文件</span><span>开始</span><span>插入</span><span>审阅</span><span>视图</span></div>
 {bar}
 <div style="height:150px;background:#e9e9e9;display:flex;justify-content:center;padding-top:12px"><div style="width:460px;background:#fff"></div></div></div>'''

W('ch47-01-文件正在使用', '''<div class="dlg" style="width:520px">
<h4>文件正在使用</h4>
<div>“销售部报价汇总.xlsx”已被 <b>李四</b> 锁定，无法编辑。</div>
<div style="margin-top:12px;line-height:2.2">
<div class="hl" style="padding:0 6px">●  以只读方式打开（R）</div>
<div>○  保存并编辑此文件的副本（M）</div>
<div>○  原始文件可用时接收通知（N）</div></div>
<div class="btns"><span class="btn p">确定</span><span class="btn">取消</span></div></div>''',
  note='有人用不支持多人同时编辑的方式打开了文件，你就会看到这个窗口。一般选「以只读方式打开」先看，等对方关闭后再编辑。窗口文字以实际为准。')

bar = '''<div class="hl" style="background:#fff4ce;padding:8px 16px;font-size:13px;display:flex;align-items:center;gap:12px"><span class="ic i-warn"></span><b>受保护的视图</b><span>注意 — 来自 Internet 的文件可能包含病毒。除非需要编辑，否则保持在受保护的视图中比较安全。</span><span class="btn" style="margin-left:auto;white-space:nowrap">启用编辑</span></div>'''
W('ch47-02-受保护的视图', word(bar), note='从邮件附件、网页下载的文件，Word 会用「受保护的视图」打开，只能看。确认文件可信后点「启用编辑」。来源不明的文件不要点。')

bar = '''<div class="hl" style="background:#e1effa;padding:8px 16px;font-size:13px;display:flex;align-items:center;gap:12px"><span class="ic i-lockf"></span><b>只读</b><span>你只有查看此文件的权限。</span><span class="btn" style="margin-left:auto;white-space:nowrap">请求编辑权限</span></div>'''
W('ch47-03-只有查看权限', word(bar, title='销售部报价汇总 - Excel', color='#107c41'), note='文件是别人共享给你「可以查看」的，打开后提示只读。需要修改，请文件主人改成「可以编辑」（第 26 章 26.2 节）。提示文字以实际为准。')

bar = '''<div class="hl" style="background:#fde7e9;padding:8px 16px;font-size:13px;display:flex;align-items:center;gap:12px"><span class="ic i-st-err"></span><b>上传被阻止</b><span>需要登录以将更改上传到 OneDrive - 示例科技。</span><span class="btn p" style="margin-left:auto;white-space:nowrap">登录</span></div>'''
W('ch47-04-上传被阻止', word(bar, title='周报-第52周 - Word'), note='Word 不能把修改保存到云上，常见原因是登录过期或者改过密码。点「登录」，用工作账号重新登录。提示文字以实际为准。')

right = '<span class="hl" style="display:flex;gap:6px;align-items:center;padding:2px 6px;border-radius:12px">张三 <span class="av s p">张三</span></span>'
bar = '''<div style="background:#fff4ce;padding:8px 16px;font-size:13px;display:flex;align-items:center;gap:12px"><span class="ic i-warn"></span><span>此文件属于另一个帐户。若要保存更改，请使用 zhangsan@sample.com.cn 登录。</span><span class="btn" style="margin-left:auto;white-space:nowrap">切换帐户</span></div>'''
W('ch47-05-Office账号和文件不一致', word(bar, title='报价单 · OneDrive - 示例科技', color='#107c41', right=right),
  note='红框：Excel 右上角是个人账号（橙色头像），而文件在工作 OneDrive 里。这时自动保存可能是灰的，保存也可能失败。点「切换帐户」换成工作账号（第 13 章 13.6 节）。提示文字是示意，以实际为准。')
