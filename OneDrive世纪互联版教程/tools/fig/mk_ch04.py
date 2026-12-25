from mk import *
U='https://login.partner.microsoftonline.cn/...'
write('ch04-01-输入密码', browser(U,'登录到你的帐户',login_card('''
<div class="small" style="margin-bottom:6px">← zhangsan@sample.com.cn</div>
<h3>输入密码</h3>
<div class="input hl">••••••••</div>
<div class="link">忘记了密码?</div>
<div class="btns"><span class="btn p hl-o">登录</span></div>''')))
write('ch04-02-更新密码', browser(U,'更新密码',login_card('''
<div class="small" style="margin-bottom:6px">zhangsan@sample.com.cn</div>
<h3>更新密码</h3>
<div class="small">你需要更新密码，因为这是你首次登录，或者你的密码已过期。</div>
<div class="input ph"><span class="badge" style="width:20px;height:20px;font-size:12px">1</span> 当前密码</div>
<div class="input ph"><span class="badge" style="width:20px;height:20px;font-size:12px">2</span> 新密码</div>
<div class="input ph"><span class="badge" style="width:20px;height:20px;font-size:12px">3</span> 确认密码</div>
<div class="btns"><span class="btn p">登录</span></div>''')),
 note='① 填 IT 给的初始密码；② ③ 两次填同一个新密码。')
write('ch04-03-需要更多信息', browser(U,'登录到你的帐户',login_card('''
<div class="small" style="margin-bottom:6px">zhangsan@sample.com.cn</div>
<h3>需要更多信息</h3>
<div style="line-height:1.8">你的组织需要更多信息来保护你的帐户安全</div>
<div class="link">使用其他帐户</div>
<div class="link">了解详细信息</div>
<div class="btns"><span class="btn p hl">下一步</span></div>''')))
write('ch04-04-选择电话验证', browser('https://mysignins.windowsazure.cn/register','保护你的帐户','''
<div style="padding:26px 40px;background:#fff">
 <div style="font-size:22px;font-weight:600;text-align:center;margin-bottom:6px">保护你的帐户</div>
 <div class="small center" style="margin-bottom:16px">你的组织要求你设置以下方法来证明你是谁。</div>
 <div style="font-size:17px;font-weight:600">电话</div>
 <div class="small" style="margin:6px 0 10px">你可以通过接听电话或发送短信验证码证明你是谁。你要使用哪个电话号码?</div>
 <div style="display:flex;gap:10px">
   <div class="hl" style="border:1px solid #888;padding:5px 10px;width:170px">中国 (+86) <span style="font-size:10px">▼</span></div>
   <div class="hl" style="border:1px solid #888;padding:5px 10px;flex:1">138 0000 0000</div>
 </div>
 <div style="margin:12px 0;line-height:2"><div><b>●</b> 向我发送短信验证码</div><div class="muted">○ 给我打电话</div></div>
 <div style="display:flex;justify-content:space-between;align-items:center"><span class="link" style="color:#0067b8">我想设置其他方法</span><span class="btn p hl-o">下一步</span></div>
</div>''', width=760), note='页面上默认可能先显示 Microsoft Authenticator 应用。公司没有要求用应用时，点「我想设置其他方法」→ 选「电话」，就会出现这个页面。')
write('ch04-05-输入短信验证码', browser('https://mysignins.windowsazure.cn/register','保护你的帐户','''
<div style="padding:26px 40px;background:#fff">
 <div style="font-size:22px;font-weight:600;text-align:center;margin-bottom:16px">保护你的帐户</div>
 <div style="font-size:17px;font-weight:600">电话</div>
 <div class="small" style="margin:6px 0 10px">我们刚刚向 +86 13800000000 发送了一个 6 位验证码。请在下方输入代码。</div>
 <div class="hl" style="border:1px solid #888;padding:5px 10px;width:240px">482915</div>
 <div class="link" style="color:#0067b8;margin:10px 0">重新发送代码</div>
 <div style="display:flex;justify-content:flex-end;gap:8px"><span class="btn">上一步</span><span class="btn p hl-o">下一步</span></div>
</div>''', width=760))
write('ch04-06-保持登录状态', browser(U,'登录到你的帐户',login_card('''
<div class="small" style="margin-bottom:6px">zhangsan@sample.com.cn</div>
<h3>保持登录状态?</h3>
<div style="line-height:1.8">执行此操作可减少要求你登录的次数。</div>
<div style="margin:14px 0"><span style="display:inline-block;width:14px;height:14px;border:1px solid #333;vertical-align:middle"></span> 不再显示此消息</div>
<div class="btns"><span class="btn hl-o">否</span><span class="btn p hl">是</span></div>''')),
 note='自己专用的办公电脑：可以选「是」。公用电脑、借来的电脑：一定选「否」。')
write('ch04-07-加入收藏夹', '''<div class="browser" style="width:820px">
  <div class="tabs"><div class="tab">主页 | Microsoft 365</div></div>
  <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr"><span class="lock"></span><span class="u">https://portal.partner.microsoftonline.cn</span><span style="margin-left:auto;font-size:16px" class="hl">☆</span></div></div>
  <div style="height:30px;border-bottom:1px solid #e1e1e1;display:flex;align-items:center;gap:16px;padding:0 14px;font-size:12px"><span class="hl-o" style="padding:2px 6px"><span class="ms-logo" style="transform:scale(.6);vertical-align:middle"><i></i><i></i><i></i><i></i></span> 公司 Office 门户</span><span><span class="ic i-od-blue"></span> 我的 OneDrive</span></div>
  <div style="position:relative;height:210px;background:#fafafa">
    <div class="dlg abs" style="right:20px;top:6px;width:340px;padding:16px 18px">
      <h4>已添加到收藏夹</h4>
      <div class="small">名称</div><div style="border:1px solid #888;padding:3px 8px;margin-bottom:8px">公司 Office 门户</div>
      <div class="small">文件夹</div><div style="border:1px solid #888;padding:3px 8px">收藏夹栏 <span style="font-size:10px">▼</span></div>
      <div class="btns" style="margin-top:12px"><span class="btn">删除</span><span class="btn p">完成</span></div>
    </div>
  </div>
</div>''', note='红框：地址栏右侧的星形按钮（也可以按 Ctrl+D）。橙框：添加到「收藏夹栏」后，地址栏下面直接显示，点一下就能打开。')
write('ch04-08-网页版界面各区域', '''<div class="browser" style="width:940px">
  <div class="tabs"><div class="tab"><span class="ic i-od-blue"></span>我的文件 - OneDrive</div></div>
  <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr"><span class="lock"></span><span class="u">https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/...</span></div></div>
  <div class="page od" style="width:938px">
    <div class="hdr"><span class="waffle"></span><span class="app">OneDrive</span><div class="search">搜索 <span class="badge" style="margin-left:auto">2</span></div><span class="ic i-gear w"></span><div class="me">张三</div><span class="badge">1</span></div>
    <div class="main">
      <div class="left" style="position:relative"><span class="badge abs" style="right:6px;top:6px">3</span>
        <div class="who">张三</div>
        <div class="it">主页</div><div class="it on">我的文件</div><div class="it">共享</div><div class="it">收藏夹</div><div class="it">回收站</div>
        <div class="sec">浏览文件来源</div><div class="it"><span class="ic i-sp"></span>销售部</div>
      </div>
      <div class="right" style="display:flex">
       <div style="flex:1">
        <div class="cmd" style="position:relative"><span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span><span class="badge abs" style="right:6px;top:10px">4</span></div>
        <div class="crumb">我的文件</div>
        <div style="position:relative"><span class="badge abs" style="right:6px;top:4px">5</span>
        <table class="files">
          <tr><th>名称</th><th>修改时间</th><th>修改者</th><th>文件大小</th><th>共享</th></tr>
          <tr><td><div class="namecell"><span class="ic i-folder"></span>报价</div></td><td>12月20日</td><td>张三</td><td>3 个项目</td><td>专用</td></tr>
          <tr class="sel"><td><div class="namecell"><span class="ic i-excel"></span>2026年客户名单.xlsx</div></td><td>12月22日</td><td>张三</td><td>86 KB</td><td>已共享</td></tr>
          <tr><td><div class="namecell"><span class="ic i-word"></span>产品介绍.docx</div></td><td>12月18日</td><td>张三</td><td>1.2 MB</td><td>专用</td></tr>
        </table></div>
       </div>
       <div class="pane" style="position:relative"><span class="badge abs" style="right:6px;top:6px">6</span><b>2026年客户名单.xlsx</b><div class="small" style="margin-top:10px;line-height:1.9">有访问权限<br>张三（所有者）<br>李四（可编辑）<br><br>修改时间 12月22日<br>大小 86 KB</div></div>
      </div>
    </div>
  </div>
</div>''')
write('ch04-09-注销', '''<div style="width:460px;position:relative;height:300px;background:#fafafa;border:1px solid #ddd;border-radius:8px">
  <div style="height:48px;background:#0f6cbd;border-radius:8px 8px 0 0;display:flex;justify-content:flex-end;align-items:center;padding:0 14px"><div class="hl" style="width:30px;height:30px;border-radius:50%;background:#c7e0f4;color:#0f548c;display:flex;align-items:center;justify-content:center;font-size:12px;font-weight:700">张三</div></div>
  <div class="menu abs" style="right:12px;top:58px;width:330px;padding:14px">
    <div style="display:flex;justify-content:space-between"><span class="small">示例科技</span><span class="hl-o" style="color:#0067b8;padding:0 4px">注销</span></div>
    <div style="display:flex;gap:12px;align-items:center;margin-top:12px"><span style="width:56px;height:56px;border-radius:50%;background:#c7e0f4;color:#0f548c;display:flex;align-items:center;justify-content:center;font-weight:700">张三</span>
    <div><b>张三</b><div class="small">zhangsan@sample.com.cn</div><div style="color:#0067b8;font-size:13px">查看帐户</div></div></div>
  </div>
</div>''')
