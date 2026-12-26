#!/usr/bin/env python3
# 第 12 章示意图：个人版和企业版同时用
from mk_ch10_13_ui import *

# 12-01 两个账号对照（原理图）
W('ch12-01-两个账号对照', '''<div class="row-flex" style="width:820px">
 <div class="card" style="flex:1;border-color:#888">
  <h5><span class="ic lg i-od-white"></span> 个人版</h5>
  <table class="grid" style="width:100%;margin-top:6px">
   <tr><th style="width:96px">任务栏云朵</th><td>白色</td></tr>
   <tr><th>资源管理器</th><td>OneDrive - Personal</td></tr>
   <tr><th>电脑上的位置</th><td>C:\\Users\\zhangsan\\OneDrive</td></tr>
   <tr><th>账号</th><td>zhangsan1980@outlook.com</td></tr>
   <tr><th>网页</th><td>onedrive.live.com</td></tr>
   <tr><th>放什么</th><td><b>只放私人文件</b></td></tr>
  </table>
 </div>
 <div class="card blue" style="flex:1">
  <h5><span class="ic lg i-od-blue"></span> 企业版（世纪互联）</h5>
  <table class="grid" style="width:100%;margin-top:6px;background:#fff">
   <tr><th style="width:96px">任务栏云朵</th><td>蓝色</td></tr>
   <tr><th>资源管理器</th><td>OneDrive - 示例科技</td></tr>
   <tr><th>电脑上的位置</th><td>C:\\Users\\zhangsan\\OneDrive - 示例科技</td></tr>
   <tr><th>账号</th><td>zhangsan@sample.com.cn</td></tr>
   <tr><th>网页</th><td>sample-my.sharepoint.cn</td></tr>
   <tr><th>放什么</th><td><b>所有工作文件</b></td></tr>
  </table>
 </div>
</div>''', ui=False)

# 12-02 资源管理器里的两个 OneDrive
tree = [node('i-folder', '主文件夹'), node('i-od-blue', 'OneDrive - 示例科技', 'on hl-o'), node('i-folder', '报价', 'l1'), node('i-folder', '周报', 'l1'),
        node('i-od-white', 'OneDrive - Personal', 'hl'), node('i-folder', '家庭照片', 'l1'),
        node('i-pc', '此电脑')]
rows = ['<tr><th>名称</th><th>状态</th><th>修改日期</th><th>类型</th></tr>',
        '<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-folder"></span> 周报</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/19 17:05</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-folder"></span> 桌面</td><td><span class="ic i-st-ok"></span></td><td>2026/12/21 8:50</td><td>文件夹</td></tr>',
        '<tr><td><span class="ic i-excel"></span> 2026年客户名单.xlsx</td><td><span class="ic i-st-ok"></span></td><td>2026/12/22 10:12</td><td>Microsoft Excel 工作表</td></tr>']
W('ch12-02-资源管理器里的两个OneDrive', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tree, rows, status='4 个项目'),
  note='橙框：蓝色云朵「OneDrive - 示例科技」，放工作文件。红框：白色云朵「OneDrive - Personal」，只放私人文件。保存、拖放之前先看左侧选中的是哪一个。')

# 12-03 OneDrive 设置 → 帐户：两个账号
content = '''<h3>帐户</h3>
<div class="card hl-o" style="display:flex;align-items:center;gap:14px">
  <span class="ic lg i-od-blue"></span><span class="av">张三</span>
  <div style="flex:1"><b>张三</b><div class="small">zhangsan@sample.com.cn</div><div class="small">OneDrive - 示例科技 · 已使用 12.3 GB，共 1,024 GB</div></div>
  <span class="btn">取消链接此电脑</span></div>
<div class="card hl" style="display:flex;align-items:center;gap:14px;margin-top:12px">
  <span class="ic lg i-od-white"></span><span class="av p">张三</span>
  <div style="flex:1"><b>张三</b><div class="small">zhangsan1980@outlook.com</div><div class="small">OneDrive - Personal · 已使用 3.1 GB，共 5 GB</div></div>
  <span class="btn">取消链接此电脑</span></div>
<div style="margin-top:14px;color:#0f6cbd">+ 添加帐户</div>'''
W('ch12-03-设置里的两个帐户', odset('帐户', content),
  note='橙框：企业版账号。红框：个人版账号。每个账号有自己的「取消链接此电脑」，操作前看清是哪一行。一台电脑上只能登录一个个人账号。')

# 12-04 企业版的管理备份
rowsb = ''
for n in ['桌面', '文档', '图片']:
    rowsb += f'<div style="display:flex;align-items:center;gap:12px;padding:9px 6px;border-bottom:1px solid #eee"><span class="ic i-folder"></span><div style="flex:1"><b>{n}</b><div class="small">已备份</div></div>{toggle(True)}</div>'
W('ch12-04-备份交给企业版', f'''<div class="dlg" style="width:520px">
<h4><span class="ic i-od-blue"></span> 备份此电脑上的文件夹</h4>
<div class="small hl-o" style="display:inline-block;padding:1px 6px;margin-bottom:8px">zhangsan@sample.com.cn</div>
{rowsb}
<div class="btns"><span class="btn">关闭</span></div>
</div>''', note='从<b>蓝色</b>云朵打开的管理备份，橙框是企业版账号。工作电脑的桌面、文档、图片要备份，就只在这里打开；个人版那边保持「未备份」。是否打开按公司要求（第 19 章）。')

# 12-05 Word 另存为：选位置
right = '''<h2>另存为</h2>
<div style="display:flex;gap:20px">
 <div style="width:270px">
  <div class="lnk" style="color:#242424;padding:6px 8px">最近</div>
  <div class="hl" style="padding:8px;background:#e1effa;display:flex;gap:8px;align-items:center"><span class="ic i-od-blue"></span><div><b>OneDrive - 示例科技</b><div class="small">zhangsan@sample.com.cn</div></div></div>
  <div class="hl-o" style="padding:8px;margin-top:8px;display:flex;gap:8px;align-items:center"><span class="ic i-od-white"></span><div><b>OneDrive - 个人</b><div class="small">zhangsan1980@outlook.com</div></div></div>
  <div style="padding:8px;margin-top:8px;display:flex;gap:8px;align-items:center"><span class="ic i-pc"></span>这台电脑</div>
  <div style="padding:8px;display:flex;gap:8px;align-items:center"><span class="ic i-folder"></span>浏览</div>
 </div>
 <div style="flex:1;border-left:1px solid #ddd;padding-left:16px">
  <div class="small">OneDrive - 示例科技 › 报价</div>
  <div style="border:1px solid #888;padding:4px 8px;margin:10px 0">报价单-客户A</div>
  <div style="border:1px solid #888;padding:4px 8px;width:220px">Word 文档 (*.docx) <span style="font-size:10px">▼</span></div>
  <div style="margin-top:12px"><span class="btn p">保存</span></div>
  <div style="margin-top:16px"><div style="padding:5px 0"><span class="ic i-folder"></span> 报价</div><div style="padding:5px 0"><span class="ic i-folder"></span> 周报</div><div style="padding:5px 0"><span class="ic i-folder"></span> 项目资料</div></div>
 </div>
</div>'''
W('ch12-05-另存为选择位置', backstage(right, active='另存为', file='报价单-客户A'),
  note='红框：工作文件选「OneDrive - 示例科技」。橙框：「OneDrive - 个人」是个人版，工作文件不要选。两个名字只差几个字，看清下面的邮箱。')

# 12-06 保存对话框：设置为默认位置
W('ch12-06-设置为默认位置', '''<div style="position:relative;width:620px;height:330px">
<div class="dlg abs" style="left:0;top:0;width:520px">
 <h4>保存此文件</h4>
 <div class="small">文件名</div><div style="border:1px solid #888;padding:4px 8px;margin-bottom:10px">文档1</div>
 <div class="small">位置</div><div class="hl-o" style="border:1px solid #888;padding:4px 8px"><span class="ic i-od-blue"></span> 文档 · OneDrive - 示例科技 <span style="font-size:10px;float:right">▼</span></div>
 <div style="border:1px solid #ccc;border-top:none;padding:4px 0;background:#fff">
   <div style="padding:5px 10px;background:#e8e8e8"><span class="ic i-od-blue"></span> 报价 · OneDrive - 示例科技</div>
   <div style="padding:5px 10px"><span class="ic i-od-white"></span> 文档 · OneDrive - 个人</div>
   <div style="padding:5px 10px"><span class="ic i-pc"></span> 桌面 · 这台电脑</div>
   <div style="padding:5px 10px;color:#0067b8">更多位置...</div>
 </div>
</div>
<div class="menu abs" style="left:300px;top:150px;min-width:180px"><div class="mi hl">设置为默认位置</div><div class="mi">从列表中删除</div></div>
</div>''', note='新建的文件第一次保存时弹出的小窗口。点橙框的「位置」展开列表，在「OneDrive - 示例科技」的某个文件夹上<b>右键</b> → 「设置为默认位置」（红框）。')

# 12-07 Word 选项 → 保存
W('ch12-07-Word选项的保存设置', '''<div class="win" style="width:760px">
 <div class="tb"><div class="t">Word 选项</div><div class="ctl"><span>?</span><span>×</span></div></div>
 <div style="display:flex;min-height:330px;font-size:13px">
  <div style="width:150px;border-right:1px solid #ddd;padding:8px 0">
   <div style="padding:6px 14px">常规</div><div style="padding:6px 14px">显示</div><div style="padding:6px 14px">校对</div>
   <div style="padding:6px 14px;background:#e1effa;font-weight:600" class="hl-b">保存</div>
   <div style="padding:6px 14px">版式</div><div style="padding:6px 14px">语言</div><div style="padding:6px 14px">辅助功能</div><div style="padding:6px 14px">高级</div>
  </div>
  <div style="flex:1;padding:14px 20px;line-height:2">
   <b>自定义文档保存方式。</b>
   <div style="border-bottom:1px solid #ddd;font-weight:600;margin:6px 0">保存文档</div>
   <div><span class="chk on"></span>默认情况下自动保存 Word 中存储在云中的文件</div>
   <div>将文件保存为此格式: <span style="border:1px solid #888;padding:1px 8px">Word 文档 (*.docx) ▼</span></div>
   <div><span class="chk on"></span>保存自动恢复信息时间间隔 10 分钟</div>
   <div class="hl" style="display:inline-block;padding:0 6px"><span class="chk"></span>默认情况下保存到计算机</div>
   <div class="hl-o" style="display:flex;gap:8px;align-items:center;padding:0 6px;margin-top:6px">默认本地文件位置: <span style="border:1px solid #888;padding:1px 8px;flex:1;line-height:1.5">C:\\Users\\zhangsan\\OneDrive - 示例科技</span><span class="btn" style="padding:2px 10px">浏览...</span></div>
  </div>
 </div>
 <div style="display:flex;justify-content:flex-end;gap:8px;padding:10px 16px;border-top:1px solid #ddd"><span class="btn p">确定</span><span class="btn">取消</span></div>
</div>''', note='文件 → 选项 → 保存（蓝虚线框）。红框：「默认情况下保存到计算机」不勾，Office 默认往云上存。橙框：「默认本地文件位置」改成企业版文件夹。')

# 12-08 两种共享链接（原理图）
W('ch12-08-看链接认出账号', '''<div class="col-flex" style="width:760px">
 <div class="card blue"><h5><span class="ic i-od-blue"></span> 从企业版共享：链接里有 sharepoint.cn</h5>
  <div style="font-family:monospace;background:#fff;border:1px solid #c9d3de;padding:6px 8px;font-size:12px">https://sample-my.sharepoint.cn/:x:/g/personal/zhangsan_sample_com_cn/Eb3k...</div>
  <div class="small" style="margin-top:6px">受公司的共享规则管理；你离职后由公司按规定处理</div></div>
 <div class="card red"><h5><span class="ic i-od-white"></span> 从个人版共享：链接里是 1drv.ms 或 onedrive.live.com</h5>
  <div style="font-family:monospace;background:#fff;border:1px solid #e06666;padding:6px 8px;font-size:12px">https://1drv.ms/x/s!AkH7...</div>
  <div class="small" style="margin-top:6px">公司管不到；工作文件<b>不能</b>从这里发出去</div></div>
</div>''', ui=False)

# 12-09 Edge 两个配置文件
W('ch12-09-Edge的两个配置文件', '''<div class="browser" style="width:760px">
  <div class="tabs"><div class="tab">新建标签页</div></div>
  <div class="bar"><span class="nav-btn">←</span><span class="nav-btn">→</span><span class="nav-btn rl"></span><div class="addr"><span class="u" style="color:#777">搜索或输入 Web 地址</span></div><span class="av s hl-b">工作</span></div>
  <div style="position:relative;height:340px;background:#fafafa">
   <div class="abs" style="right:10px;top:6px;width:330px;background:#fff;border:1px solid #ccc;border-radius:8px;box-shadow:0 6px 16px rgba(0,0,0,.18);padding:14px;font-size:13px">
     <div class="hl-o" style="display:flex;gap:10px;align-items:center;padding:6px"><span class="av">张三</span><div><b>工作</b><div class="small">zhangsan@sample.com.cn</div></div></div>
     <div class="small" style="margin:14px 0 6px">其他配置文件</div>
     <div class="hl" style="display:flex;gap:10px;align-items:center;padding:6px"><span class="av s p">个人</span><div><b>个人</b><div class="small">zhangsan1980@outlook.com</div></div></div>
     <div style="border-top:1px solid #eee;margin-top:12px;padding-top:10px;color:#0067b8">+ 设置新配置文件</div>
     <div style="padding-top:8px;color:#0067b8">以来宾身份浏览</div>
   </div>
  </div>
</div>''', note='点地址栏右侧的配置文件图标（蓝虚线框）。橙框：当前窗口是「工作」配置文件，打开公司的网址用它。红框：点「个人」会打开一个单独的个人窗口。')

# 12-10 拖动等于移动（原理图）
W('ch12-10-拖动等于移动', '''<div style="width:820px">
<div class="row-flex">
 <div class="card blue" style="flex:1"><h5><span class="ic i-od-blue"></span> OneDrive - 示例科技</h5><div style="line-height:2"><span class="ic i-excel"></span> 报价单.xlsx <span class="tag">① 被删除</span></div><div class="small">→ 企业版云上也删除（进入企业版回收站）<br>→ 同事收到的共享链接失效</div></div>
 <div class="arrow-r">→</div>
 <div class="card" style="flex:1;border-color:#888"><h5><span class="ic i-od-white"></span> OneDrive - Personal</h5><div style="line-height:2"><span class="ic i-excel"></span> 报价单.xlsx <span class="tag o">② 新上传</span></div><div class="small">→ 上传到个人版云上<br>→ 公司的保护规则管不到它</div></div>
</div>
<div class="note" style="margin-top:12px">在资源管理器里，把文件从一个 OneDrive 文件夹<b>拖</b>到另一个，因为两个文件夹都在 C 盘，Windows 做的是<b>移动</b>：①原来那边删掉，②新的那边上传。对两个 OneDrive 来说，就是"企业版删除了一个文件，个人版新增了一个文件"。</div>
</div>''', ui=False)
