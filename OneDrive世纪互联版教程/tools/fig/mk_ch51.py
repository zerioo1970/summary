#!/usr/bin/env python3
# 第 51 章示意图：登录失败
from mk import write, login_card, browser
from mk_odc import setup_win

write('ch51-01-找不到账户', setup_win('''<span class="ic i-od-blue xl"></span>
<h3>设置 OneDrive</h3>
<div class="in hl">zhangsan@sample.com</div>
<div style="color:#c50f1f;font-size:13px;margin:6px 0" class="hl-o">我们找不到使用该电子邮件地址的帐户。请检查后重试。</div>
<div class="bt"><span class="btn p">登录</span></div>'''),
  note='红框：邮箱少了「.cn」，输错了。橙框：提示找不到账户。先核对邮箱。提示文字以实际为准。')

page = login_card('''<div class="small" style="margin-bottom:6px">zhangsan@sample.com.cn</div>
<h3>你无法访问此资源</h3>
<div style="line-height:1.8;font-size:14px">你的登录成功，但不符合访问此资源的条件。例如，你可能正从管理员限制的浏览器、应用、位置或设备登录。</div>
<div class="link hl" style="display:inline-block;padding:0 4px">更多详细信息</div>''')
write('ch51-02-被组织策略阻止', browser('https://login.partner.microsoftonline.cn/...', '登录到你的帐户', page),
      note='密码是对的，但公司的安全规则不允许你从这台设备、这个地点或这个程序登录。点「更多详细信息」（红框）把信息截图发给 IT。提示文字以实际为准。')

page = login_card('''<h3>故障排除详细信息</h3>
<div class="small" style="line-height:2;font-family:monospace">
<span class="hl" style="padding:0 3px">错误代码: 53003</span><br>
请求 ID: 3f2a8c1e-...-9d41<br>
关联 ID: 7b6e0d22-...-a15c<br>
时间戳: 2026-12-29T02:14:07Z<br>
应用名称: Microsoft OneDrive<br>
设备平台: Windows 10</div>
<div class="link">复制信息到剪贴板</div>''')
write('ch51-03-故障排除详细信息', browser('https://login.partner.microsoftonline.cn/...', '登录到你的帐户', page),
      note='「更多详细信息」里的内容，IT 排查时需要。点「复制信息到剪贴板」，粘贴到发给 IT 的消息里，或者截图。这里的数字都是虚构的示例；Windows 11 也可能显示为 Windows 10，是正常的。')

write('ch51-04-需要登录的提示', '''<div style="position:relative;width:440px;height:260px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div style="padding:14px;line-height:1.7"><div style="display:flex;gap:10px"><span class="ic lg i-warn"></span><div><b>需要你的凭据</b>
 <div class="small">你的密码可能已更改。请登录以继续同步。</div></div></div>
 <div style="display:flex;justify-content:flex-end;margin-top:12px"><span class="btn p hl">登录</span></div></div>
</div></div>''', note='改密码以后，OneDrive 会提示重新登录。点「登录」（红框），输入新密码。提示文字以实际为准。')

write('ch51-05-登录失败的原因', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:240px">提示或现象</th><th>常见原因</th><th style="width:150px">看哪一节</th></tr>
<tr><td>跳到了国际版的登录页、要个人账号</td><td>网址不对；电脑上记着别的账号</td><td>51.1</td></tr>
<tr><td>找不到账户、账户不存在</td><td>邮箱输错；账号没开通或被停用</td><td>51.2</td></tr>
<tr><td>一直要求输入密码</td><td>改过密码；电脑上保存的登录信息乱了</td><td>51.3</td></tr>
<tr><td>你无法访问此资源、设备不符合要求</td><td>公司的安全规则阻止了这次登录</td><td>51.4</td></tr>
<tr><td>"需要你的凭据""请登录"</td><td>改过密码，或者登录过期</td><td>51.5</td></tr>
<tr><td>账户已锁定</td><td>连续输错密码太多次</td><td>本章问题 1</td></tr>
</table>''', ui=False)
