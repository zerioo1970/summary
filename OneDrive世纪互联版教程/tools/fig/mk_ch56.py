#!/usr/bin/env python3
# 第 56 章示意图：常见错误提示和错误码
from mk_odset import write

write('ch56-01-带错误代码的提示', '''<div class="win" style="width:520px">
 <div class="tb"><div class="t"><span class="ic i-od-blue"></span>Microsoft OneDrive</div><div class="ctl"><span>×</span></div></div>
 <div style="padding:26px 34px;text-align:center;line-height:1.8">
  <span class="ic xl i-warn"></span>
  <div style="font-size:18px;font-weight:600;margin:8px 0">连接到 OneDrive 时出现问题</div>
  <div class="small">请检查你的 Internet 连接，然后重试。</div>
  <div class="hl" style="display:inline-block;margin-top:10px;padding:2px 8px;font-family:monospace">错误代码: 0x8004de40</div>
  <div style="display:flex;gap:8px;justify-content:center;margin-top:16px"><span class="btn p">重试</span><span class="btn">关闭</span></div>
 </div></div>''', note='错误代码（红框）一般以 0x 开头，后面是 8 位数字和字母。把它一字不差地抄下来或截图，到 56.2 节的表里查。窗口文字以实际为准。')

rows = [('0x8004de40', '连不上 OneDrive 的服务器', '检查网络；公司网络、VPN 拦截时找 IT（第 55 章）'),
        ('0x8004de85、0x8004de8a', '登录的账号和 OneDrive 记录的账号对不上', '设置 → 帐户里看账号是否正确；取消链接后用正确的工作账号重新登录（第 40 章）'),
        ('0x8004de90', 'OneDrive 没有设置完成', '打开 OneDrive，把登录和设置步骤做完（第 14 章）'),
        ('0x8004de96、0x8004def0、0x8004def4', '密码改过、过期，或者登录信息失效', '用新密码重新登录（第 51 章 51.5 节）；不行再清除保存的账号（第 54 章）'),
        ('0x8004def7', '账号空间超出，或者账号被暂停', '清理空间（第 45 章）；账号被暂停的找 IT'),
        ('0x80070005', 'OneDrive 更新失败，或者公司策略阻止了某项设置（例如备份文件夹）', '重启电脑后让 OneDrive 自动更新；涉及备份文件夹的找 IT'),
        ('0x8007016a', '云文件服务没有运行（按需文件用不了）', '确认 OneDrive 在运行；重启电脑；不行重置 OneDrive（第 53 章）'),
        ('0x80070194', '云文件服务意外退出', '重启电脑；不行重置 OneDrive（第 53 章）'),
        ('0x8004ded2、0x80040c81', 'OneDrive 内部状态出错', '重置 OneDrive（第 53 章）'),
        ('错误代码 6', '连接服务器超时', '检查网络，稍后重试（第 55 章）'),
        ('53003（登录页上）', '登录被公司的安全规则阻止', '截图"更多详细信息"找 IT（第 51 章 51.4 节）')]
t = '<table class="grid" style="width:900px;background:#fff"><tr><th style="width:230px">错误代码</th><th style="width:270px">意思</th><th>处理</th></tr>'
for a, b, c in rows:
    t += f'<tr><td style="font-family:monospace">{a}</td><td>{b}</td><td>{c}</td></tr>'
t += '</table>'
write('ch56-02-错误码速查', t, ui=False)
