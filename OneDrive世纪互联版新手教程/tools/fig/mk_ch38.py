#!/usr/bin/env python3
# 第 38 章示意图：保护账号和电脑
from mk import write, browser
from share_ui import mail

write('ch38-01-账号被盗的后果', '''<div class="card red" style="width:820px">
<h5><span class="ic i-warn"></span> 别人拿到了你的账号和密码，他就能：</h5>
<div class="row-flex" style="margin-top:8px">
<div class="card" style="flex:1"><div class="small">看到、下载你 OneDrive 里<b>所有</b>文件</div></div>
<div class="card" style="flex:1"><div class="small">打开同事共享给你的文件、团队的文件</div></div>
<div class="card" style="flex:1"><div class="small">以你的名义共享文件给外人、发邮件</div></div>
<div class="card" style="flex:1"><div class="small">删除、加密你的文件</div></div>
</div></div>''', ui=False)

page = '''<div style="display:flex;min-height:330px;background:#fff;font-size:13px">
<div style="width:190px;background:#faf9f8;border-right:1px solid #eee;padding:14px 0;line-height:2.4">
<div style="padding-left:16px">概述</div><div style="padding-left:16px;background:#e1effa;border-left:3px solid #0f6cbd;font-weight:600" class="hl">安全信息</div><div style="padding-left:16px">设备</div><div style="padding-left:16px">密码</div><div style="padding-left:16px" class="hl-o">最近的活动</div></div>
<div style="flex:1;padding:20px 26px">
<div style="font-size:21px;font-weight:600">安全信息</div>
<div class="small" style="margin:4px 0 14px">以下是你用于登录帐户或重置密码的方法。</div>
<div style="color:#0067b8;margin-bottom:10px">+ 添加登录方法</div>
<table class="grid" style="width:100%"><tr><td style="width:140px"><b>电话</b></td><td>+86 13800000000</td><td style="color:#0067b8">更改　删除</td></tr>
<tr><td><b>密码</b></td><td>上次更新时间：12 天前</td><td style="color:#0067b8">更改</td></tr></table>
</div></div>'''
write('ch38-02-安全信息页面', browser('https://mysignins.windowsazure.cn/security-info', '我的登录 | 安全信息', page, width=820),
      note='在 https://mysignins.windowsazure.cn/security-info 登录后看到的页面（第 3 章网址表）。红框：安全信息，可以改手机号、加备用手机号。橙框：最近的活动，看最近有没有陌生的登录。页面以实际为准。')

page = '''<div style="padding:20px 26px;background:#fff;font-size:13px">
<div style="font-size:21px;font-weight:600;margin-bottom:12px">最近的活动</div>
<table class="grid" style="width:100%">
<tr><th>时间</th><th>地点</th><th>应用</th><th>结果</th></tr>
<tr><td>今天 09:02</td><td>上海</td><td>OneDrive</td><td>成功</td></tr>
<tr><td>昨天 18:40</td><td>上海</td><td>Office 365</td><td>成功</td></tr>
<tr class="hl" style="background:#fff0f0"><td>昨天 03:17</td><td><b>不认识的城市</b></td><td>Office 365</td><td><b>成功</b></td></tr>
<tr><td>昨天 03:15</td><td>不认识的城市</td><td>Office 365</td><td>密码错误</td></tr>
</table>
<div style="margin-top:10px;color:#0067b8">这不是我? 保护你的帐户</div></div>'''
write('ch38-03-最近的登录活动', browser('https://mysignins.windowsazure.cn/...', '我的登录 | 最近的活动', page, width=820),
      note='红框这一行：半夜、在你没去过的地方、登录成功了，很可能是别人在用你的账号。马上按 38.3 节处理。（虚构示例）')

ok = mail('李四 与你共享了「2027年报价计划.xlsx」', '<div style="line-height:1.8">李四 与你共享了一个文件。<br><span class="ic i-excel"></span> 2027年报价计划.xlsx<br><span class="btn p" style="margin-top:6px">打开</span></div>',
          frm='李四（通过 OneDrive 发送）', to='张三 &lt;zhangsan@sample.com.cn&gt;', width=400, tab='邮件 - 张三 - Outlook')
bad = mail('【重要】您有一份文件待查收，24 小时内有效', '<div style="line-height:1.8">尊敬的用户：<br>您的 Office 365 邮箱有 3 份共享文件待查收，请<b>立即登录验证</b>，否则文件将被删除。<br><span class="btn p" style="margin-top:6px;background:#c50f1f;border-color:#c50f1f">立即登录查看</span><div class="small muted">链接：http://office365-verify.example/login</div></div>',
           frm='Office 365 管理员 &lt;admin@0ffice-365.example&gt;', to='张三 &lt;zhangsan@sample.com.cn&gt;', width=400, tab='邮件 - 张三 - Outlook')
write('ch38-04-真假共享通知', f'''<div class="row-flex" style="width:860px;align-items:flex-start">
<div style="flex:1"><div class="tag g" style="margin-bottom:6px">像真的</div>{ok}</div>
<div style="flex:1"><div class="tag" style="margin-bottom:6px">钓鱼邮件</div>{bad}</div></div>''',
      note='钓鱼邮件的特征：发件人不是你认识的同事；催你"立即""24 小时内"；要你登录"验证"；链接地址不是 sharepoint.cn、microsoftonline.cn 的官方网址（第 3 章 3.5 节）。真实共享通知的样子以实际收到的为准。')
