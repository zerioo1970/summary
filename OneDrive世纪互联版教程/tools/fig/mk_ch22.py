#!/usr/bin/env python3
# 第 22 章示意图：更改 OneDrive 文件夹位置
from mk_ch10_13_ui import W, odset, win
from mk_odc import setup_win, STYLE as ODC

# 01 移动前后
W('ch22-01-移动前后的位置', '''<div class="row-flex" style="width:860px;align-items:center">
<div class="card" style="flex:1"><h5>移动前</h5><div style="line-height:2">
<span class="ic i-folder"></span> C:\\Users\\zhangsan\\<b>OneDrive - 示例科技</b></div>
<div class="small">C 盘：剩余 8 GB <span class="tag" style="font-size:11px">快满了</span></div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1"><h5>移动后</h5><div style="line-height:2">
<span class="ic i-folder"></span> D:\\<b>OneDrive - 示例科技</b></div>
<div class="small">D 盘：剩余 300 GB；云上的文件、共享链接都不变</div></div>
</div>''', ui=False)

# 02 取消链接此电脑
content = '''<h3>帐户</h3>
<div class="card" style="display:flex;align-items:center;gap:14px">
 <span class="ic lg i-od-blue"></span><div style="flex:1"><b>张三</b><div class="small">zhangsan@sample.com.cn</div><div class="small">OneDrive - 示例科技 · 已使用 12.3 GB，共 1,024 GB</div></div>
 <span class="btn hl">取消链接此电脑</span></div>
<div class="card" style="margin-top:12px;display:flex;justify-content:space-between;align-items:center"><span>选择要在此设备上显示的文件夹</span><span class="btn">选择文件夹</span></div>'''
W('ch22-02-取消链接此电脑', odset('帐户', content), note='第 1 步：OneDrive 设置 → 帐户 → 「取消链接此电脑」（红框）。先确认是工作账号 zhangsan@sample.com.cn。')

W('ch22-03-确认取消链接', '''<div class="dlg" style="width:500px">
<h4><span class="ic i-od-blue"></span> 取消链接此电脑上的帐户?</h4>
<div>OneDrive 将停止在这台电脑上同步 zhangsan@sample.com.cn 的文件。云上的文件不会被删除，仍可在 OneDrive 网页上查看。</div>
<div class="btns"><span class="btn p hl">取消链接帐户</span><span class="btn">取消</span></div></div>''',
  note='点「取消链接帐户」。之后会弹出「设置 OneDrive」窗口，先不要登录，点右上角 × 关掉，等第 3 步移动完文件夹再登录。')

# 04 移动文件夹
W('ch22-04-剪切粘贴到D盘', '''<div class="win ex" style="width:860px">
 <div class="tb"><div class="t"><span class="ic i-folder"></span>本地磁盘 (D:)</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
 <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">› 此电脑 › 本地磁盘 (D:)</div><div class="srch">搜索 本地磁盘 (D:)</div></div>
 <div class="main" style="min-height:220px">
  <div class="tree"><div class="n"><span class="ic i-folder"></span>主文件夹</div><div class="n"><span class="ic i-pc"></span>此电脑</div><div class="n l1"><span class="ic i-folder"></span>本地磁盘 (C:)</div><div class="n l1 on"><span class="ic i-folder"></span>本地磁盘 (D:)</div></div>
  <div class="list"><table><tr><th>名称</th><th>修改日期</th><th>类型</th></tr>
   <tr><td><span class="ic i-folder"></span> 资料备份</td><td>2026/11/02 9:10</td><td>文件夹</td></tr>
   <tr class="sel"><td class="hl"><span class="ic i-folder"></span> OneDrive - 示例科技</td><td>2026/12/24 15:20</td><td>文件夹</td></tr>
  </table>
  <div class="note" style="margin:30px 20px">移动中…  已完成 62%（取消链接期间，文件夹图标旁没有云朵，是正常的）</div></div>
 </div><div class="statusbar">2 个项目</div></div>''',
  note='第 2 步：在资源管理器里打开 C:\\Users\\zhangsan，选中「OneDrive - 示例科技」，按 Ctrl + X 剪切；打开 D 盘，按 Ctrl + V 粘贴。文件多时要等一会儿。')

# 05 更改位置
W('ch22-05-向导里点更改位置', ODC + setup_win('''
<span class="ic i-folder xl"></span>
<h3>这是你的 OneDrive 文件夹</h3>
<div class="p">将文件添加到此处，以便你可以从其他设备访问这些文件，并且仍然在此电脑上保留它们。</div>
<div style="display:flex;justify-content:space-between;align-items:center;border:1px solid #ddd;border-radius:6px;padding:10px 14px;margin:16px 0;text-align:left">
 <div>你的 OneDrive 文件夹位于 <b>C:\\Users\\zhangsan\\OneDrive - 示例科技</b></div>
 <span style="color:#0067b8;white-space:nowrap;margin-left:12px;padding:2px 4px" class="hl">更改位置</span>
</div>
<div class="bt" style="justify-content:flex-end"><span class="btn p">下一步</span></div>''', width=640),
  note='第 3 步：重新打开 OneDrive 并登录，到这一页时点「更改位置」（红框），不要直接点「下一步」。')

# 06 选择 D 盘
W('ch22-06-选择D盘', '''<div class="win" style="width:640px">
 <div class="tb"><div class="t">选择 OneDrive 位置</div><div class="ctl"><span>×</span></div></div>
 <div style="display:flex;min-height:230px;font-size:13px">
  <div style="width:200px;border-right:1px solid #e5e5e5;padding:8px 0;line-height:2.2">
   <div style="padding-left:12px"><span class="ic i-pc"></span> 此电脑</div>
   <div style="padding-left:28px"><span class="ic i-folder"></span> 本地磁盘 (C:)</div>
   <div style="padding-left:28px;background:#cce4f7" class="hl"><span class="ic i-folder"></span> 本地磁盘 (D:)</div></div>
  <div style="flex:1;padding:8px 12px;line-height:2.2"><div><span class="ic i-folder"></span> 资料备份</div><div><span class="ic i-folder"></span> OneDrive - 示例科技</div></div>
 </div>
 <div style="display:flex;justify-content:flex-end;gap:8px;padding:12px;border-top:1px solid #e5e5e5"><span class="btn p hl-o">选择文件夹</span><span class="btn">取消</span></div></div>''',
  note='选「本地磁盘 (D:)」本身（红框），不要点进「OneDrive - 示例科技」里面，再点「选择文件夹」（橙框）。OneDrive 会在你选的位置下面找「OneDrive - 示例科技」这个文件夹。按钮名称以实际为准。')

# 07 已包含文件 → 使用此位置
W('ch22-07-使用此位置', ODC + setup_win('''
<span class="ic i-warn xl"></span>
<h3>此文件夹已包含文件</h3>
<div class="p" style="text-align:left">位置 D:\\OneDrive - 示例科技 中已有文件。<br>如果这些文件和 OneDrive 中的文件相同，将会合并成一组文件。</div>
<div class="bt"><span class="btn">选择新文件夹</span><span class="btn p hl">使用此位置</span></div>''', width=600),
  note='看到这个提示是正常的：D 盘里的就是你刚搬过来的文件。点「使用此位置」（红框；有的版本叫「使用此文件夹」）。')

# 08 错误做法
W('ch22-08-错误做法的后果', '''<div class="card red" style="width:820px">
<h5><span class="ic i-x"></span> 错误做法：不取消链接，直接把 OneDrive 文件夹剪切到 D 盘</h5>
<table class="grid" style="width:100%;background:#fff;margin-top:8px">
<tr><th style="width:200px">OneDrive 看到的</th><th>会发生什么</th></tr>
<tr><td>C 盘的文件夹"不见了"</td><td>可能把它当作<b>你删除了所有文件</b>，开始从云上删除（如果开着删除提醒，会弹出大量删除的警告）</td></tr>
<tr><td>或者报错"找不到 OneDrive 文件夹"</td><td>同步停止，任务栏云朵出现红叉</td></tr>
<tr><td>D 盘的文件夹</td><td>OneDrive 不认识它，里面的修改<b>不会同步</b></td></tr>
</table>
<div class="small" style="margin-top:8px">已经这样做了：马上按本章常见问题 1 处理，不要点确认删除。</div></div>''', ui=False)
