from odpage import *

BASE = ['报价', '周报', '客户名单', '产品介绍']
CMD = '<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>'

# 01 新建菜单
write('ch05-01-新建菜单', od(
    '<span class="plus hl">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>',
    '我的文件', head() + rows(BASE),
    overlay=menu([('<span class="ic i-folder"></span>文件夹', 'on hl'), '-',
                  '<span class="ic i-word"></span>Word 文档', '<span class="ic i-excel"></span>Excel 工作簿',
                  '<span class="ic i-ppt"></span>PowerPoint 演示文稿', '<span class="ic i-file"></span>其他类型…'],
                 'left:14px;top:46px;width:230px'), body_h=360),
    note='新版界面里这个按钮可能叫「+ 创建或上传」，点开后菜单里同样有「文件夹」和 Word、Excel、PowerPoint。')

# 02 给文件夹起名
write('ch05-02-给文件夹起名', od(CMD, '我的文件', head() + rows(BASE),
    overlay='''<div class="dlg abs" style="left:110px;top:60px;width:400px">
<h4>创建文件夹</h4>
<div class="small">输入名称</div>
<div class="hl" style="border:1px solid #888;border-radius:4px;padding:5px 10px;margin-top:4px">2026-报价</div>
<div class="btns"><span class="btn">取消</span><span class="btn p hl-o">创建</span></div></div>''', body_h=300))

# 03 上传菜单
write('ch05-03-上传菜单', od(
    '<span class="plus">+ 新建</span><span class="hl" style="padding:2px 6px">↑ 上传</span><span>排序</span><span>视图</span>',
    '我的文件', head() + rows(BASE),
    overlay=menu([('<span class="ic i-file"></span>文件', 'on hl-o'), '<span class="ic i-folder"></span>文件夹'],
                 'left:100px;top:46px;width:170px'), body_h=300),
    note='「文件」：一次选一个或多个文件上传。「文件夹」：把整个文件夹连同里面的子文件夹一起上传（5.3 节）。')

# 04 拖进浏览器
write('ch05-04-拖进浏览器', '''<div style="position:relative;width:980px;height:490px">
<div style="position:absolute;left:0;top:0">''' + od(CMD, '报价', head() + rows(['报价单']) +
    '<tr><td colspan="5" style="padding:0"><div style="margin:12px;height:120px;border:3px dashed #1f6feb;border-radius:8px;background:#eef6ff;display:flex;align-items:center;justify-content:center;color:#0f548c;font-size:15px">在这里松开鼠标，文件就上传到「报价」文件夹</div></td></tr>',
    body_h=360, width=760) + '''</div>
<div class="win ex abs" style="left:560px;top:150px;width:410px">
  <div class="tb"><div class="t"><span class="ic i-folder"></span>下载</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
  <div class="list"><table>
   <tr><th>名称</th><th>大小</th></tr>
   <tr class="sel"><td><span class="ic i-excel"></span> 报价单-华东区.xlsx</td><td>42 KB</td></tr>
   <tr class="sel"><td><span class="ic i-excel"></span> 报价单-华南区.xlsx</td><td>39 KB</td></tr>
   <tr><td><span class="ic i-zip"></span> 驱动程序.zip</td><td>15 MB</td></tr>
  </table></div>
</div>
<div class="abs" style="left:520px;top:390px;background:#fff;border:1px solid #999;border-radius:4px;padding:4px 10px;box-shadow:0 3px 8px rgba(0,0,0,.25);font-size:13px"><span class="ic i-excel"></span> 2 个项目 <span class="tag b">+ 复制</span></div>
</div>''', note='在文件资源管理器里选中文件，按住鼠标左键拖到浏览器的文件列表里再松开。拖进去之前，先在网页上打开要放进去的文件夹。')

# 05 上传进度
write('ch05-05-上传进度', od(CMD, '报价', head() + rows(['报价单',
    ('i-excel', '报价单-华东区.xlsx', '几秒前', '张三', '42 KB', '专用'),
    ('i-excel', '报价单-华南区.xlsx', '几秒前', '张三', '39 KB', '专用')], cls={}),
    overlay='''<div class="abs" style="right:14px;top:52px;width:300px;display:flex;flex-direction:column;gap:10px">
<div class="card" style="padding:10px 12px;box-shadow:0 4px 12px rgba(0,0,0,.15)"><div style="display:flex;justify-content:space-between"><b>正在上传 2 个项目</b><span class="muted">×</span></div>
<div class="small" style="margin:4px 0 6px">到 报价</div><div style="height:6px;background:#e1e1e1;border-radius:3px"><div style="width:55%;height:6px;background:#0f6cbd;border-radius:3px"></div></div></div>
<div class="card hl" style="padding:10px 12px;box-shadow:0 4px 12px rgba(0,0,0,.15)"><div style="display:flex;justify-content:space-between"><b><span class="ic i-check"></span> 已上传 2 个项目</b><span class="muted">×</span></div>
<div class="small" style="margin-top:4px">到 报价</div></div></div>''', body_h=300),
    note='上面是上传过程中，下面是上传完成。完成后提示会自动消失，列表里出现新文件，修改时间显示「几秒前」。')

# 06 下载多个文件
write('ch05-06-下载多个文件', '''<div style="position:relative;width:960px;height:500px">
<div style="position:absolute;left:0;top:0">''' + od(
    '<span class="hl" style="padding:2px 6px">↓ 下载</span><span>共享</span><span>复制链接</span><span>删除</span><span>…</span><span style="margin-left:auto" class="tag b">已选择 2 个</span>',
    '我的文件', head(check=True) + rows(['报价', '周报', '客户名单', '产品介绍', '合同模板'], sel=('客户名单', '产品介绍'), check=True),
    body_h=380, width=940) + '''</div>
<div class="menu abs hl-o" style="right:20px;top:86px;width:330px;padding:12px">
 <div style="display:flex;justify-content:space-between;margin-bottom:8px"><b>下载</b><span class="muted">…</span></div>
 <div style="display:flex;gap:10px;align-items:center"><span class="ic i-zip lg"></span><div><div>OneDrive_1_2026-12-22.zip</div><div class="small" style="color:#0f6cbd">打开文件</div></div></div>
</div></div>''', note='勾选两个或更多文件（或选中文件夹）再点「下载」，浏览器下载的是一个 zip 压缩包。Edge 右上角会弹出下载面板（橙框）。压缩包的名字以实际为准。')

# 07 新建 Word 后打开的网页
write('ch05-07-新建的Word文档', browser('https://sample-my.sharepoint.cn/:w:/r/personal/zhangsan_sample_com_cn/...', '文档.docx', '''
<div style="background:#185abd;color:#fff;height:44px;display:flex;align-items:center;gap:14px;padding:0 14px">
 <span class="waffle" style="width:18px;height:18px;background-image:radial-gradient(#fff 1.6px, transparent 1.8px);background-size:6px 6px"></span>
 <b style="font-size:16px">Word</b>
 <span class="hl" style="padding:2px 8px;background:#2b6fd1;border-radius:4px">文档 · 已保存 ▼</span>
 <div style="flex:1"></div><span>张三</span></div>
<div style="display:flex;gap:20px;padding:8px 16px;border-bottom:1px solid #ddd;font-size:13px"><span>文件</span><b style="border-bottom:2px solid #185abd">开始</b><span>插入</span><span>布局</span><span>引用</span><span>审阅</span><span>视图</span></div>
<div style="background:#f3f3f3;height:300px;display:flex;justify-content:center;padding-top:20px">
 <div style="width:420px;background:#fff;box-shadow:0 1px 4px rgba(0,0,0,.2);padding:40px 50px;font-size:13px;color:#999">|</div></div>
''', width=760), note='新建的文件会在浏览器新标签页里打开，名字默认是「文档」之类。点红框里的名字可以改名。文件已经存进了你刚才所在的 OneDrive 文件夹。')

# 08 同名文件
write('ch05-08-同名文件', od(CMD, '报价', head() + rows(['报价单']),
    overlay='''<div class="dlg abs" style="left:70px;top:50px;width:470px">
<h4>已存在同名文件</h4>
<div>此位置已有名为「报价单.xlsx」的文件。要替换现有文件，还是保留两者？</div>
<div class="btns"><span class="btn">取消</span><span class="btn hl-o">保留两者</span><span class="btn p hl">替换</span></div></div>''', body_h=280),
    note='红框「替换」：新文件覆盖旧文件，旧内容进入版本历史。橙框「保留两者」：新文件自动改名（例如「报价单 1.xlsx」）。对话框文字以实际为准。')

# 09 浏览器确认上传文件夹
write('ch05-09-确认上传文件夹', od(CMD, '我的文件', head() + rows(BASE),
    overlay='''<div class="dlg abs" style="left:90px;top:40px;width:440px">
<h4>要将 14 个文件上传到此站点吗？</h4>
<div>这样做将上传“项目资料”中的所有文件。只有在你信任该站点的情况下，才执行此操作。</div>
<div class="btns"><span class="btn p hl">上传</span><span class="btn">取消</span></div></div>''', body_h=300),
    note='选好文件夹后，Edge 会先问一次是否上传，点「上传」。这是浏览器的安全提示，文字以你电脑上的为准。')
