#!/usr/bin/env python3
# 第 24 章示意图：共享链接的几种类型
from mk import write, browser, login_card
from share_ui import share_dialog, link_settings
def N(t, w=470):
    return f'<div class="note" style="margin-top:10px;width:{w+44}px">{t}</div>'

write('ch24-01-打开链接设置', share_dialog('报价单.xlsx', hl_link='hl', hl_gear='hl-o'),
      note='红框：点「复制链接」下面这行字，打开「链接设置」。这行字说明当前链接谁能打开、能做什么。橙框：有的版本点齿轮进入。')

write('ch24-02-链接设置四个选项', link_settings(scope='org', hl_scope='hl', show_extra=False) + N('红框里四选一，决定「谁能用这个链接打开」。「其他设置」决定「打开后能做什么」。选好后点「应用」。这种链接一般没有到期日期和密码可设。'))

def person(t, ok):
    ic = 'i-check' if ok else 'i-x'
    return f'<div style="display:flex;align-items:center;gap:6px;padding:3px 0"><span class="ic {ic}"></span>{t}</div>'
cards = [
    ('red', '任何人', '不用登录', [('李四（同事）', 1), ('刘经理（客户）', 1), ('被转发到的任何人', 1)]),
    ('blue', '示例科技 中拥有链接的人员', '要用公司账号登录', [('李四（同事）', 1), ('转发给的其他同事', 1), ('刘经理（客户）', 0)]),
    ('green', '特定人员', '要用被指定的账号登录', [('李四（你填写的人）', 1), ('转发给的其他同事', 0), ('刘经理（客户）', 0)]),
    ('gray', '已拥有访问权限的人员', '不增加任何权限', [('本来就有权限的人', 1), ('其他人', 0)]),
]
html = '<div class="row-flex" style="width:980px">'
for c, t, sub, ps in cards:
    html += f'<div class="card {c}" style="flex:1"><h5>{t}</h5><div class="small" style="margin-bottom:8px">{sub}</div>'
    html += ''.join(person(p, ok) for p, ok in ps) + '</div>'
html += '</div>'
write('ch24-03-每种链接谁能打开', html, ui=False,
      note='张三把同一个文件的链接发给李四，李四又转发出去。绿色勾：能打开；红色叉：打不开。')

write('ch24-04-可查看阻止下载到期密码', link_settings(scope='anyone', allow_edit=False, block_dl=True,
      expire='2027/1/31', pwd='••••••••', hl_more='hl') + N('示例：「任何人」链接，取消「允许编辑」，勾「阻止下载」，到期日期 2027/1/31，设了密码。到期日期和密码一般只有「任何人」链接才能设。'))

write('ch24-05-任何人选项是灰的', link_settings(scope='org', gray_anyone=True, hl_scope='hl', show_extra=False) + N('「任何人」是灰色、点不了：公司管理员关闭了这种链接。这是公司的规定，自己改不了。'))

U = 'https://sample-my.sharepoint.cn/:x:/g/personal/zhangsan_sample_com_cn/...'
write('ch24-06-打开链接要求输入密码', browser(U, '验证访问权限', login_card('''
<h3>输入密码</h3>
<div class="small">此链接受密码保护。请输入共享人提供的密码。</div>
<div class="input hl">••••••••</div>
<div class="btns"><span class="btn p hl-o">验证</span></div>''')),
      note='收到带密码的链接的人，打开时先看到这个页面。密码要你另外告诉对方（打电话、另一封邮件），不要和链接写在一起。')

write('ch24-07-链接已过期', browser(U, 'OneDrive', '''<div style="padding:60px 40px;text-align:center;background:#fff">
<span class="ic i-warn xl"></span>
<div class="hl" style="display:inline-block;font-size:20px;font-weight:600;margin:14px 0 8px;padding:2px 8px">此链接已过期</div>
<div class="small">请联系共享此项目的人员，获取新链接。</div>
</div>''', width=700))
