#!/usr/bin/env python3
# 第 13 章示意图：在 Word 和 Excel 里登录工作账号
from mk_ch10_13_ui import *

def acct_right(logged=True, extra_user='', hl_user=False, hl_prod=False):
    if logged:
        user = f'''<div class="lbl">用户信息</div>
  <div class="{'hl' if hl_user else ''}" style="display:flex;gap:12px;align-items:center;padding:4px"><span class="av">张三</span><div><b>张三</b><div class="small">zhangsan@sample.com.cn</div></div></div>
  <div class="lnk">注销</div><div class="lnk">切换帐户</div>{extra_user}
  <div class="lbl">已连接的服务</div>
  <div style="display:flex;gap:8px;align-items:center"><span class="ic i-od-blue"></span><div>OneDrive - 示例科技<div class="small">zhangsan@sample.com.cn</div></div></div>'''
        prod = f'''<div class="{'hl-o' if hl_prod else ''}" style="padding:6px 8px;line-height:1.7"><b>订阅产品</b><br>Microsoft 365 企业应用版<br><span class="small">属于: zhangsan@sample.com.cn</span></div>'''
    else:
        user = '''<div class="lbl">用户信息</div>
  <div class="small" style="line-height:1.8;margin-bottom:10px">登录后可从任何位置访问你的文档，并享受个性化体验。</div>
  <span class="btn hl" style="padding:6px 28px">登录</span>'''
        prod = '''<div style="padding:6px 8px;line-height:1.7;color:#a4262c"><b>需要激活</b><br><span class="small">登录工作帐户后才能继续使用。</span></div>'''
    return f'''<h2>帐户</h2>
<div class="cols">
 <div class="col">{user}</div>
 <div class="col">
  <div class="lbl">产品信息</div>
  <div style="display:flex;gap:8px;align-items:center;margin-bottom:10px"><span class="ms-logo"><i></i><i></i><i></i><i></i></span><span style="font-size:18px">Microsoft 365</span></div>
  {prod}
  <div style="margin-top:14px"><span class="tile">管理帐户</span><span class="tile">更新选项</span><span class="tile">关于 Word</span></div>
 </div>
</div>'''

# 01 第一次打开 Word 的登录提示
W('ch13-01-第一次打开Word的登录提示', '''<div style="position:relative;width:760px;height:430px;background:#f3f3f3;border:1px solid #ccc;border-radius:8px">
 <div class="wtitle" style="background:#185abd;border-radius:8px 8px 0 0"><span>Word</span><span class="sp"></span><span>—</span><span>□</span><span>×</span></div>
 <div class="dlg abs" style="left:140px;top:70px;width:480px">
  <div style="display:flex;gap:8px;align-items:center;margin-bottom:10px"><span class="ms-logo"><i></i><i></i><i></i><i></i></span>Microsoft 365</div>
  <h4>登录以设置 Office</h4>
  <div class="small" style="line-height:1.8">使用与 Office 关联的帐户登录。公司员工请使用工作帐户。</div>
  <div class="btns" style="justify-content:flex-start"><span class="btn p hl">登录</span><span class="btn">创建帐户</span></div>
 </div></div>''', note='第一次打开 Word 时可能弹出这个窗口。点「登录」，输入工作账号。不要点「创建帐户」。窗口文字以你电脑上的为准。')

# 02 文件 → 帐户（未登录）
W('ch13-02-帐户页未登录', backstage(acct_right(logged=False)), note='没有弹出登录窗口时：文件 → 帐户，点红框里的「登录」。')

# 03 输入工作邮箱
W('ch13-03-输入工作邮箱', '''<div class="win" style="width:520px">
 <div class="tb"><div class="t">登录</div><div class="ctl"><span>×</span></div></div>
 <div style="padding:34px 44px 30px">
  <div style="display:flex;gap:8px;align-items:center;font-size:15px;color:#5e5e5e;margin-bottom:14px"><span class="ms-logo"><i></i><i></i><i></i><i></i></span>Microsoft</div>
  <div style="font-size:22px;font-weight:600;margin-bottom:6px">登录</div>
  <div class="small">若要继续使用 Word，请输入你的工作帐户</div>
  <div class="hl" style="border-bottom:1px solid #666;padding:6px 0;margin:16px 0">zhangsan@sample.com.cn</div>
  <div style="display:flex;justify-content:flex-end"><span class="btn p hl-o">下一步</span></div>
 </div></div>''', note='输入完整的工作邮箱，点「下一步」。Office 会根据邮箱自动转到世纪互联的登录页，接着输入密码和手机验证码（和第 4 章相同）。')

# 04 允许组织管理设备
W('ch13-04-允许组织管理设备', '''<div class="win" style="width:560px">
 <div class="tb"><div class="t">Microsoft 帐户</div><div class="ctl"><span>×</span></div></div>
 <div style="padding:28px 40px 26px;line-height:1.8">
  <div style="font-size:21px;font-weight:600;margin-bottom:8px">在所有应用中保持登录状态</div>
  <div class="small">Windows 将记住你的帐户，并自动将你登录到此设备上的应用和网站。这将减少你被要求登录的次数。</div>
  <div class="hl" style="margin:16px 0;padding:6px 8px"><span class="chk on"></span>允许我的组织管理我的设备 <span class="badge" style="width:20px;height:20px;font-size:12px;margin-left:6px">1</span></div>
  <div class="small muted" style="margin-bottom:14px">选择此选项意味着你的管理员可以安装应用、控制设置，并远程重置你的设备。你的组织可能要求你启用此选项以访问数据和应用。</div>
  <div style="display:flex;justify-content:space-between;align-items:center">
   <span class="hl-o" style="color:#0067b8;padding:2px 4px">否，仅登录此应用 <span class="badge o" style="width:20px;height:20px;font-size:12px">3</span></span>
   <span class="btn p hl" style="padding:5px 30px">确定</span></div>
  <div style="text-align:right;margin-top:4px"><span class="badge" style="width:20px;height:20px;font-size:12px">2</span></div>
 </div></div>''', note='① 复选框「允许我的组织管理我的设备」；② 「确定」；③ 左下角的链接「否，仅登录此应用」。每种选法的结果见正文 13.4 节的表。')

# 05 登录成功后右上角
W('ch13-05-登录成功后的Word', '''<div class="win" style="width:820px">
 <div class="wtitle" style="background:#185abd">
   <span class="hl-o" style="padding:2px 6px;border-radius:4px">自动保存 <span class="tg" style="background:#fff"></span></span>
   <span>文档1 - Word</span><span class="sp"></span>
   <span class="hl" style="display:flex;gap:6px;align-items:center;padding:2px 6px;border-radius:12px">张三 <span class="av s">张三</span></span>
   <span>—</span><span>□</span><span>×</span></div>
 <div style="height:44px;background:#f3f3f3;border-bottom:1px solid #ddd;display:flex;gap:20px;align-items:center;padding:0 16px;font-size:13px"><span>文件</span><span>开始</span><span>插入</span><span>设计</span><span>布局</span><span>引用</span><span>审阅</span><span>视图</span></div>
 <div style="height:200px;background:#e9e9e9;display:flex;justify-content:center;padding-top:16px"><div style="width:420px;background:#fff;box-shadow:0 1px 4px rgba(0,0,0,.2)"></div></div>
</div>''', note='红框：右上角显示你的名字和头像，说明已登录。橙框：左上角的「自动保存」开关，文件存到 OneDrive 后才能打开（第 28 章）。')

# 06 文件 → 帐户（已登录）
W('ch13-06-帐户页已登录', backstage(acct_right(hl_user=True, hl_prod=True)),
  note='红框：用户信息是工作账号。橙框：订阅产品「属于」工作账号。产品名称以你电脑上显示的为准，没有「需要激活」之类的红字提示就是正常的。')

# 07 切换帐户
sw = '''<h2>帐户</h2>
<div class="cols"><div class="col">
 <div class="lbl">用户信息</div>
 <div style="display:flex;gap:12px;align-items:center"><span class="av p">张三</span><div><b>张三</b><div class="small">zhangsan1980@outlook.com</div></div></div>
 <div class="lnk">注销</div><div class="lnk hl" style="display:inline-block;padding:0 4px">切换帐户</div>
</div><div class="col" style="position:relative">
 <div class="menu" style="width:330px;padding:12px;position:absolute;left:-60px;top:140px">
  <div class="small muted" style="margin-bottom:6px">帐户</div>
  <div class="mi hl-o"><span class="av s">张三</span><div>张三<div class="small">zhangsan@sample.com.cn</div></div></div>
  <div class="mi"><span class="av s p">张三</span><div>张三<div class="small">zhangsan1980@outlook.com</div></div></div>
  <div class="sep"></div><div class="mi" style="color:#0067b8">+ 添加帐户</div>
 </div></div></div>'''
W('ch13-07-切换帐户', backstage(sw), note='当前是个人账号（橙色头像）。点「切换帐户」（红框），选工作账号（橙框）。不需要个人账号时，切到个人账号后点「注销」。')
