#!/usr/bin/env python3
# 第 25 章示意图：共享给公司外部的人
from mk import write, browser, login_card
from share_ui import share_dialog, chip, mail

def N(t, w):
    return f'<div class="note" style="margin-top:10px;width:{w}px">{t}</div>'

ext_chip = chip('liu@kehu.example').replace(' ×</span>', ' <span class="tag gray" style="font-size:11px;padding:0 5px">外部</span> ×</span>')
warn = '''<div class="hl" style="display:flex;gap:8px;align-items:flex-start;background:#fff4ce;border:1px solid #f2c94c;border-radius:4px;padding:8px 10px;margin-top:10px;font-size:13px;line-height:1.6">
<span class="ic i-warn"></span><div>你正在与组织外部的人员共享。共享后，文件可能会在中国境外被访问。</div></div>'''
d = share_dialog('产品介绍.docx', to_html=ext_chip, perm='可以查看', hl_to='hl-o',
                 msg='刘经理您好，产品介绍请查收。', extra=warn)
write('ch25-01-共享给外部时的警告', d + N('橙框：输入客户的邮箱，名字旁边标着「外部」。红框：世纪互联版共享给外部人员时会出现警告，提示文件可能被中国境外访问。警告的具体文字以你看到的为准。', 520))

write('ch25-02-外部人员收到的邮件', mail('张三 与你共享了“产品介绍.docx”', '''
 <div style="font-size:15px;margin-bottom:10px"><b>张三</b>（zhangsan@sample.com.cn）与你共享了一个文件</div>
 <div style="background:#f5f5f5;border-left:3px solid #0f6cbd;padding:8px 12px;margin-bottom:12px">刘经理您好，产品介绍请查收。</div>
 <div style="display:inline-flex;align-items:center;gap:10px;border:1px solid #ddd;border-radius:6px;padding:10px 14px"><span class="ic i-word lg"></span><b>产品介绍.docx</b></div>
 <div style="margin-top:14px"><span class="btn p hl">打开</span></div>
 <div class="small" style="margin-top:14px">此链接仅适用于直接收件人，转发后无法使用。</div>''',
 to='刘经理 &lt;liu@kehu.example&gt;', url='https://mail.kehu.example/inbox', tab='收件箱 - 客户公司邮箱'),
 note='刘经理在他自己公司的邮箱里收到邀请邮件，点红框里的「打开」。')

U = 'https://sample-my.sharepoint.cn/:w:/g/personal/zhangsan_sample_com_cn/...'
write('ch25-03-请求发送验证码', browser(U, '验证你的身份', login_card('''
<h3>验证你的身份</h3>
<div style="line-height:1.8">你收到了一个用于访问以下项目的安全链接：</div>
<div style="margin:8px 0"><span class="ic i-word"></span> <b>产品介绍.docx</b></div>
<div class="small" style="line-height:1.8">要打开它，我们需要向 <b>liu@kehu.example</b> 发送一个验证码。</div>
<div class="btns"><span class="btn p hl">发送代码</span></div>''')),
 note='刘经理点「打开」后看到这一页。点「发送代码」，验证码会发到他收邀请的那个邮箱。')

write('ch25-04-验证码邮件', mail('你的验证码', '''
 <div style="line-height:1.9">请使用以下验证码访问共享的项目：</div>
 <div class="hl" style="display:inline-block;font-size:28px;font-weight:700;letter-spacing:6px;margin:10px 0;padding:2px 10px">53817264</div>
 <div class="small" style="line-height:1.8">验证码在一段时间后失效。如果你没有请求此验证码，可以忽略这封邮件。</div>''',
 frm='系统通知（no-reply）', to='刘经理 &lt;liu@kehu.example&gt;', url='https://mail.kehu.example/inbox',
 tab='收件箱 - 客户公司邮箱'),
 note='验证码邮件是系统自动发的，不是张三发的。没在收件箱里就看「垃圾邮件」。')

write('ch25-05-输入验证码', browser(U, '验证你的身份', login_card('''
<h3>输入验证码</h3>
<div class="small" style="line-height:1.8">我们已向 liu@kehu.example 发送了一个验证码。</div>
<div class="input hl">53817264</div>
<div class="link">未收到代码? 重新发送</div>
<div class="btns"><span class="btn p hl-o">验证</span></div>''')),
 note='把邮件里的数字填进红框，点橙框里的「验证」。验证通过后，文件在浏览器里打开。')

write('ch25-06-世纪互联版和国际版账号不相通', '''<div style="width:900px">
<div class="row-flex">
 <div class="card blue" style="flex:1"><h5>世纪互联版（示例科技）</h5><div class="small" style="line-height:1.8">登录页 login.partner.microsoftonline.cn<br>文件在 sample-my.sharepoint.cn</div><div style="margin-top:8px"><span class="ic i-person"></span> 张三 zhangsan@sample.com.cn</div></div>
 <div style="align-self:center;text-align:center;width:150px"><div style="font-size:26px;color:#e03131">× </div><div class="small">两边是独立的系统<br>默认互相不认账号</div></div>
 <div class="card orange" style="flex:1"><h5>国际版（客户公司）</h5><div class="small" style="line-height:1.8">登录页 login.microsoftonline.com<br>文件在 kehu.sharepoint.com</div><div style="margin-top:8px"><span class="ic i-person"></span> 刘经理 liu@kehu.example</div></div>
</div>
<div class="card green" style="margin-top:14px"><h5>通常的做法</h5><div style="line-height:1.8">张三用「特定人员」共享给 liu@kehu.example → 刘经理<b>不用他公司的账号登录</b>，改用<b>邮箱验证码</b>打开。<br>两家公司的 IT 都在管理后台做了跨云协作设置后，才可能直接用国际版账号登录，这要找 IT。</div></div>
</div>''', ui=False)

block = '''<div class="hl" style="display:flex;gap:8px;align-items:flex-start;background:#fde7e9;border:1px solid #e06666;border-radius:4px;padding:8px 10px;margin-top:10px;font-size:13px;line-height:1.6">
<span class="ic i-st-err"></span><div>组织的策略不允许你与这些用户共享。</div></div>'''
write('ch25-07-公司禁止外部共享', share_dialog('产品介绍.docx', to_html=chip('liu@kehu.example'), perm='可以查看', extra=block)
      + N('公司关闭了外部共享，或者不允许共享给这个域名的邮箱时，输入外部邮箱后会出现类似的红色提示，「发送」点不了或发送失败。', 520))
