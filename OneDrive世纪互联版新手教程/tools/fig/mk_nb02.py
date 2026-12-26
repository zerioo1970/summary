# 新手教程第 02 章的新图（由 ch03-04、ch38-02 改写，去掉完整版章号）
from mk import *
import os
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'src')

write('nb02-01-真假登录页', '''<div style="width:820px">
<table class="grid" style="width:100%">
<tr><th style="width:90px"></th><th>地址栏里看到的网址</th><th style="width:250px">判断</th></tr>
<tr><td class="center"><span class="ic lg i-check"></span></td><td>https://login.<b>partner.microsoftonline.cn</b>/...</td><td>世纪互联官方登录页，可以输入密码</td></tr>
<tr><td class="center"><span class="ic lg i-check"></span></td><td>https://<b>sample-my.sharepoint.cn</b>/...</td><td>你公司的 OneDrive（sample 换成你公司的名字）</td></tr>
<tr><td class="center"><span class="ic lg i-x"></span></td><td>https://login.microsoftonline.<b>com</b>/...</td><td>国际版官方登录页，世纪互联账号登录不了</td></tr>
<tr><td class="center"><span class="ic lg i-x"></span></td><td>https://login-partner-microsoftonline<b>.cn.verify-account.example</b>/...</td><td><b style="color:#c50f1f">仿冒网站</b>：网址里有 partner、microsoftonline 等字样，但真正的结尾不是 microsoftonline.cn</td></tr>
<tr><td class="center"><span class="ic lg i-x"></span></td><td>http://<b>202.xx.xx.xx</b>/office365/login.html</td><td><b style="color:#c50f1f">仿冒网站</b>：用一串数字做网址</td></tr>
</table></div>''', ui=False,
 note='看网址时，看第一个 <b>/</b> 前面的部分的<b>结尾</b>：必须是 <b>microsoftonline.cn</b>、<b>sharepoint.cn</b> 等官方网址（2.2 节的网址表）。第 4、5 行是虚构的仿冒网址。')

write('nb02-02-安全信息页面', '''<div class="browser" style="width:820px">
  <div class="tabs"><div class="tab">我的登录 | 安全信息</div></div>
  <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr"><span class="lock"></span><span class="u">https://mysignins.windowsazure.cn/security-info</span></div></div>
  <div class="page"><div style="display:flex;min-height:300px;background:#fff;font-size:13px">
<div style="width:190px;background:#faf9f8;border-right:1px solid #eee;padding:14px 0;line-height:2.4">
<div style="padding-left:16px">概述</div><div style="padding-left:16px;background:#e1effa;border-left:3px solid #0f6cbd;font-weight:600">安全信息</div><div style="padding-left:16px">设备</div><div style="padding-left:16px">密码</div><div style="padding-left:16px">最近的活动</div></div>
<div style="flex:1;padding:20px 26px">
<div style="font-size:21px;font-weight:600">安全信息</div>
<div class="small" style="margin:4px 0 14px">以下是你用于登录帐户或重置密码的方法。</div>
<div style="margin-bottom:10px"><span class="hl-o" style="color:#0067b8;padding:2px 6px">+ 添加登录方法</span> <span class="badge">2</span></div>
<table class="grid" style="width:100%"><tr><td style="width:140px"><b>电话</b></td><td>+86 13800000000</td><td style="color:#0067b8"><span class="hl" style="padding:1px 4px">更改</span>　删除 <span class="badge">1</span></td></tr>
<tr><td><b>密码</b></td><td>上次更新时间：12 天前</td><td style="color:#0067b8">更改</td></tr></table>
</div></div></div>
</div>''', note='在 https://mysignins.windowsazure.cn/security-info 登录后看到的页面。① 电话后面的「更改」：换成新手机号。② 「添加登录方法」：加一个备用手机号。页面文字以实际为准。')

write('nb02-03-无法访问你的帐户', browser('https://login.partner.microsoftonline.cn/...', '登录到你的帐户', login_card('''
<h3>登录</h3>
<div class="input">zhangsan@sample.com.cn</div>
<div class="link hl" style="display:inline-block;padding:2px 6px">无法访问你的帐户?</div>
<div class="btns"><span class="btn p">下一步</span></div>''')),
 note='红框：忘记密码时点这里。也可能写成「忘记了密码?」，在输入密码的那一页上（文字以你看到的为准）。要公司开通了自助重置，并且你设置过手机验证（2.5 节）才能用。')
