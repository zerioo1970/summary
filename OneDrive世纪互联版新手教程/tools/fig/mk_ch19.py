from mk_odset import *

# 19-01 原理：备份前后
write('ch19-01-备份文件夹是什么', '''<div class="row-flex">
<div class="card gray" style="width:330px"><h5>备份前</h5>
<div style="line-height:2"><span class="ic i-folder"></span> C:\\Users\\zhangsan\\Desktop（桌面）<br><span class="ic i-folder"></span> C:\\Users\\zhangsan\\Documents（文档）<br><span class="ic i-folder"></span> C:\\Users\\zhangsan\\Pictures（图片）</div>
<div class="small" style="margin-top:6px">只在这台电脑上。硬盘坏了、电脑丢了，文件就没了</div></div>
<div class="arrow-r">→</div>
<div class="card blue" style="width:390px"><h5><span class="ic i-od-blue"></span> 备份后</h5>
<div style="line-height:2"><span class="ic i-od-blue"></span> C:\\Users\\zhangsan\\OneDrive - 示例科技<br>
<span style="padding-left:24px"><span class="ic i-folder"></span> 桌面</span><br><span style="padding-left:24px"><span class="ic i-folder"></span> 文档</span><br><span style="padding-left:24px"><span class="ic i-folder"></span> 图片</span></div>
<div class="small" style="margin-top:6px">三个文件夹搬进 OneDrive，自动同步到云上。桌面上看到的还是原来那些文件</div></div>
</div>''', ui=False)

# 19-02 同步和备份选项卡
write('ch19-02-同步和备份选项卡', settings('sync', '''<h3>同步和备份</h3>
<div class="blk hl"><span class="ic i-pc lg"></span><div class="tx"><b>将重要的电脑文件夹备份到 OneDrive</b><div class="sub">桌面、文档和图片等文件夹将在 OneDrive 中受到保护，并可在其他设备上使用。</div></div><span class="btn">管理备份</span></div>
<div class="sec">首选项</div>
<div class="blk"><div class="tx">在我登录到 Windows 时启动 OneDrive</div><span class="tg"></span></div>
<div class="blk"><div class="tx">设备处于按流量计费的网络时暂停同步</div><span class="tg"></span></div>
<div class="blk"><div class="tx">设备处于节电模式时暂停同步</div><span class="tg"></span></div>
<div class="sec">高级设置 <span style="font-size:10px">▼</span></div>'''))

# 19-03 管理备份对话框
row = lambda name, size, on, hl='': f'<div class="blk {hl}"><span class="ic i-folder lg"></span><div class="tx"><b>{name}</b><div class="sub">{size}</div></div><span class="tg{"" if on else " off"}"></span></div>'
write('ch19-03-管理备份对话框', '''<div class="dlg" style="width:560px;position:relative">
<h4>备份此电脑上的文件夹</h4>
<div class="small" style="margin-bottom:10px">这些文件夹将同步到 OneDrive。新文件和现有文件将被添加到 OneDrive，即使你丢失此电脑，也可以在其他设备上访问它们。</div>
<div class="sw" style="width:auto">''' + row('桌面', '未备份 · 1.2 GB', True, 'hl') + row('文档', '未备份 · 3.5 GB', True, 'hl') + row('图片', '未备份 · 0.6 GB', True, 'hl') + row('音乐', '未备份', False) + row('视频', '未备份', False) + '''</div>
<div class="small">OneDrive 中剩余空间：987 GB</div>
<div class="btns"><span class="btn">取消</span><span class="btn p hl-o">开始备份</span></div>
</div>''', note='红框：打开要备份的文件夹的开关。橙框：点「开始备份」（有的版本叫「保存更改」）。按钮和文件夹列表以你电脑上的界面为准。')

# 19-04 备份进行中
write('ch19-04-备份进行中', f'''<div style="position:relative;width:420px;height:400px;background:#f3f5f8;border-radius:8px;padding:20px">
{flyout(status='正在上传 1,286 个文件 · 剩余 2.1 GB', status_icon='i-st-sync', body_rows='<div class="row"><span class="ic i-word"></span><div>产品介绍.docx<div class="sub">正在上传到 文档</div></div></div><div class="row"><span class="ic i-img"></span><div>展会现场.jpg<div class="sub">正在上传到 图片</div></div></div><div class="row"><span class="ic i-excel"></span><div>报价单.xlsx<div class="sub">已上传到 桌面 · 刚刚</div></div></div>')}
<div class="taskbar abs" style="left:0;right:0;bottom:0;border-radius:0 0 8px 8px"><div class="tray"><span class="ic i-st-sync hl"></span><span>中</span></div><div class="clock">10:45<br>2026/12/22</div></div>
</div>''', note='备份进行中：云朵上显示两个蓝箭头，弹出窗口显示还剩多少。这时可以照常用电脑。')

# 19-05 桌面的真实位置
write('ch19-05-桌面的真实位置', explorer('桌面', '<span class="hl" style="padding:0 4px">C:\\Users\\zhangsan\\OneDrive - 示例科技\\桌面</span>',
    n('主文件夹', 'i-folder') + n('桌面', 'i-folder', cls='on') + n('OneDrive - 示例科技', 'i-od-blue') + n('桌面', lv=1) + n('文档', lv=1) + n('图片', lv=1) + n('此电脑', 'i-pc'),
    r('报价单.xlsx', 'i-excel', 'i-st-ok', '2026/12/22 10:12', 'Microsoft Excel 工作表') + r('合同模板.pdf', 'i-pdf', 'i-st-cloud', '2026/12/10 11:02', 'PDF 文件') + r('临时', st='i-st-ok', date='2026/12/21 16:20'),
    status='3 个项目'), note='打开备份后，点左侧的「桌面」，在地址栏里点一下，会显示它的真实位置在 OneDrive - 示例科技 里面。')

# 19-06 关闭备份时的选择
write('ch19-06-关闭备份的选择', '''<div class="dlg" style="width:560px">
<h4>停止备份「桌面」?</h4>
<div>停止备份后，新文件不会再添加到 OneDrive。请选择现有文件保存在哪里：</div>
<div style="margin:12px 0;line-height:2.2">
 <div style="padding:2px 8px"><span class="rb"></span> <b>仅保留在 OneDrive 中</b><div class="small" style="padding-left:22px;line-height:1.5">文件从这台电脑的桌面上移走，留在云上的「桌面」文件夹里</div></div>
 <div style="padding:2px 8px;margin-top:8px"><span class="rb"></span> <b>仅保留在我的电脑上</b><div class="small" style="padding-left:22px;line-height:1.5">文件回到 C:\\Users\\zhangsan\\Desktop，从 OneDrive 中删除</div></div>
</div>
<div class="btns"><span class="btn">取消</span><span class="btn p">停止备份</span></div>
</div>''', note='微软帮助说明：停止备份时要选文件留在 OneDrive 还是留在电脑上。对话框的标题、选项文字以你电脑上的界面为准；较早的 OneDrive 版本不显示这两个选项。')

# 19-07 桌面图标都变成云朵
def di(name, icon, st):
    return f'<div class="di"><span class="ic xl {icon}"></span><span class="ic {st} ov"></span>{name}</div>'
write('ch19-07-桌面图标带云朵', f'''<div class="desk" style="height:250px"><style>.desk .di .ov{{top:24px}}</style>
{di('报价单.xlsx','i-excel','i-st-cloud')}{di('产品介绍.docx','i-word','i-st-cloud')}{di('合同模板.pdf','i-pdf','i-st-ok')}{di('临时','i-folder','i-st-pin')}{di('周报.docx','i-word','i-st-sync')}
<div class="note abs" style="left:20px;bottom:16px;width:560px">桌面图标左下角出现云朵、绿勾、蓝箭头等小图标，说明桌面已经备份到 OneDrive，图标的意思和第 16 章一样。</div>
</div>''')
