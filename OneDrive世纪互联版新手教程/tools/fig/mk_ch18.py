from mk_odset import *

# 18-01 打开设置：点云朵 → 齿轮 → 设置
write('ch18-01-打开OneDrive设置', f'''<div style="position:relative;width:640px;height:440px;background:#f3f5f8;border-radius:8px">
  <div class="abs" style="left:20px;top:20px">{flyout(body_rows='<div class="row"><span class="ic i-excel"></span><div>报价单.xlsx<div class="sub">已在 OneDrive - 示例科技 中更新 · 5 分钟前</div></div></div><div class="row"><span class="ic i-word"></span><div>产品介绍.docx<div class="sub">已在 OneDrive - 示例科技 中更新 · 1 小时前</div></div></div>', gear_hl='hl')}</div>
  <span class="badge abs" style="left:356px;top:8px">2</span>
  {gear_menu(hl='设置', style='left:250px;top:62px;width:200px')}
  <span class="badge abs" style="left:460px;top:66px">3</span>
  <div class="taskbar abs" style="left:0;right:0;bottom:0;border-radius:0 0 8px 8px"><div class="tray"><span>∧</span><span class="ic i-od-blue hl"></span><span class="badge" style="width:20px;height:20px;font-size:12px">1</span><span>中</span></div><div class="clock">10:30<br>2026/12/22</div></div>
</div>''', note='① 点任务栏右下角的蓝色云朵；② 点弹出窗口右上角的齿轮（帮助和设置）；③ 点「设置」。')

# 18-02 帐户选项卡
write('ch18-02-帐户选项卡', settings('acct', '''<h3>帐户</h3>
<div class="blk"><span class="ic i-od-blue lg"></span><div class="tx"><b>张三</b><div class="sub">zhangsan@sample.com.cn</div><div class="sub">已使用 12.6 GB / 1 TB</div></div><span class="lnk">取消链接此电脑</span></div>
<div class="blk hl"><span class="ic i-folder"></span><div class="tx"><b>选择文件夹</b><div class="sub">选择在此电脑上提供哪些 OneDrive 文件夹</div></div><span class="btn">选择文件夹</span></div>
<div class="blk"><span class="ic i-sp"></span><div class="tx">销售部 - 文档<div class="sub">C:\\Users\\zhangsan\\示例科技\\销售部 - 文档</div></div><span class="lnk">停止同步</span></div>
<div class="lnk" style="margin-top:10px">+ 添加帐户</div>'''))

# 18-03 选择文件夹对话框
write('ch18-03-选择文件夹对话框', '''<div class="dlg" style="width:560px">
<h4><span class="ic i-od-blue"></span> 选择文件夹</h4>
<div>选择要在「OneDrive - 示例科技」文件夹中提供的文件夹。这些文件夹将按需提供。</div>
<div style="margin:10px 0"><span class="cb part"></span> 使所有文件可用</div>
<div class="small">或使这些文件夹可见：</div>
<div style="border:1px solid #ccc;padding:8px 12px;margin-top:4px;line-height:2.1">
 <div><span class="cb on">✓</span> <span class="ic i-folder"></span> 报价（12.4 MB）</div>
 <div><span class="cb on">✓</span> <span class="ic i-folder"></span> 周报（3.1 MB）</div>
 <div class="hl" style="display:inline-block;padding-right:8px"><span class="cb"></span> <span class="ic i-folder"></span> 项目资料（8.6 GB）</div>
 <div><span class="cb on">✓</span> <span class="ic i-folder"></span> 桌面（0.9 GB）</div>
</div>
<div class="small" style="margin-top:8px">位置：C:\\Users\\zhangsan\\OneDrive - 示例科技<br>所选项占用的空间：1.0 GB　　驱动器 C: 上的剩余空间：18.2 GB</div>
<div class="btns"><span class="btn p hl-o">确定</span><span class="btn">取消</span></div>
</div>''', note='红框：取消勾选「项目资料」，这台电脑上就不再显示它。橙框：点「确定」生效。')

# 18-04 取消勾选后：电脑上没了，网页上还在（原理图）
pc = explorer('OneDrive - 示例科技', '› OneDrive - 示例科技',
              n('OneDrive - 示例科技', 'i-od-blue', cls='on') + n('报价', lv=1) + n('周报', lv=1) + n('桌面', lv=1),
              r('报价') + r('周报', st='i-st-cloud') + r('桌面'), width=520,
              head='<tr><th>名称</th><th>状态</th><th>修改日期</th><th>类型</th></tr>', status='3 个项目')
web = '''<div class="browser" style="width:360px">
<div class="bar"><div class="addr"><span class="lock"></span><span class="u" style="font-size:11px">sample-my.sharepoint.cn/...</span></div></div>
<div class="page od" style="width:358px"><div class="hdr" style="height:36px"><span class="app" style="font-size:14px">OneDrive</span></div>
<div class="crumb" style="font-size:15px">我的文件</div>
<table class="files"><tr><th>名称</th><th>修改时间</th></tr>
<tr><td><div class="namecell"><span class="ic i-folder"></span>报价</div></td><td>12月20日</td></tr>
<tr><td><div class="namecell"><span class="ic i-folder"></span>周报</div></td><td>12月19日</td></tr>
<tr class="sel"><td><div class="namecell"><span class="ic i-folder"></span><b>项目资料</b></div></td><td>12月15日</td></tr>
<tr><td><div class="namecell"><span class="ic i-folder"></span>桌面</div></td><td>12月22日</td></tr>
</table></div></div>'''
write('ch18-04-取消勾选后电脑和云上', f'''<div class="row-flex">
<div class="col-flex"><span class="tag gray">这台电脑：「项目资料」不见了</span>{pc}</div>
<div class="col-flex"><span class="tag g">网页上：「项目资料」还在</span>{web}</div>
</div>''', ui=False)

# 18-05 取消勾选和删除的区别（原理图）
write('ch18-05-取消勾选和删除的区别', '''<div class="row-flex">
<div class="card green" style="width:340px"><h5><span class="ic i-check"></span> 在「选择文件夹」里取消勾选</h5>
<table class="grid" style="width:100%;background:#fff"><tr><th>这台电脑</th><td>文件夹被移走，不再显示</td></tr>
<tr><th>云上</th><td><b>原样保留</b></td></tr><tr><th>其他电脑</th><td>不受影响</td></tr><tr><th>回收站</th><td>不会进回收站</td></tr></table>
<div class="small" style="margin-top:8px">相当于"这个抽屉先不搬到我桌上"</div></div>
<div class="card red" style="width:340px"><h5><span class="ic i-x"></span> 在资源管理器里按 Delete 删除</h5>
<table class="grid" style="width:100%;background:#fff"><tr><th>这台电脑</th><td>被删除</td></tr>
<tr><th>云上</th><td><b>也被删除</b></td></tr><tr><th>其他电脑</th><td>也跟着消失</td></tr><tr><th>回收站</th><td>进 OneDrive 回收站</td></tr></table>
<div class="small" style="margin-top:8px">相当于"把抽屉里的东西扔掉"</div></div>
</div>''', ui=False)

# 18-06 选择文件夹是灰的：桌面、文档、图片
write('ch18-06-备份文件夹不能取消勾选', '''<div class="dlg" style="width:520px">
<h4><span class="ic i-od-blue"></span> 选择文件夹</h4>
<div style="border:1px solid #ccc;padding:8px 12px;line-height:2.1">
 <div><span class="cb on">✓</span> <span class="ic i-folder"></span> 报价</div>
 <div><span class="cb"></span> <span class="ic i-folder"></span> 项目资料</div>
 <div class="hl" style="display:inline-block;padding-right:10px"><span class="cb on" style="background:#9bb7d4;border-color:#9bb7d4">✓</span> <span class="ic i-folder"></span> <span class="dis">桌面</span><br><span class="cb on" style="background:#9bb7d4;border-color:#9bb7d4">✓</span> <span class="ic i-folder"></span> <span class="dis">文档</span></div>
</div>
<div class="btns"><span class="btn p">确定</span><span class="btn">取消</span></div>
</div>''', note='正在备份的「桌面」「文档」「图片」是灰色的，不能在这里取消勾选。要停止，先按第 19 章 19.5 节关闭备份。')
