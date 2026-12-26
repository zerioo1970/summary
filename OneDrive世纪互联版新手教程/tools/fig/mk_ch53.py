#!/usr/bin/env python3
# 第 53 章示意图：重置 OneDrive
from mk import write

def run(cmd, hl='hl'):
    return f'''<div class="win" style="width:520px">
 <div class="tb"><div class="t">运行</div><div class="ctl"><span>×</span></div></div>
 <div style="padding:18px 20px;font-size:13px;line-height:1.8">
  <div style="display:flex;gap:12px"><span class="ic xl i-folder"></span><div>Windows 将根据你所输入的名称，为你打开相应的程序、文件夹、文档或 Internet 资源。</div></div>
  <div style="display:flex;gap:8px;align-items:center;margin-top:12px"><span>打开(O):</span><div class="{hl}" style="flex:1;border:1px solid #888;padding:3px 8px;font-family:monospace;font-size:12px">{cmd}</div></div>
  <div class="btns"><span class="btn p">确定</span><span class="btn">取消</span><span class="btn">浏览(B)...</span></div></div></div>'''

write('ch53-01-运行重置命令', run(r'%localappdata%\Microsoft\OneDrive\onedrive.exe /reset'),
      note='按 Win + R 打开「运行」，复制粘贴这条命令（红框），点「确定」。命令里的 /reset 前面有一个空格。')

write('ch53-02-找不到时换一条', '''<div class="dlg" style="width:500px">
<h4><span class="ic i-st-err"></span> %localappdata%\\Microsoft\\OneDrive\\onedrive.exe</h4>
<div>Windows 找不到“%localappdata%\\Microsoft\\OneDrive\\onedrive.exe”。请确定文件名是否正确后，再试一次。</div>
<div class="btns"><span class="btn p">确定</span></div></div>''',
      note='出现「Windows 找不到」时，说明 OneDrive 装在了别的位置，换 53.3 节里的第二条、第三条命令再试。')

write('ch53-03-重置会发生什么', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:300px">重置后</th><th>说明</th></tr>
<tr><td><span class="ic i-check"></span> 云上的文件</td><td><b>不受影响</b>，一个都不会少</td></tr>
<tr><td><span class="ic i-check"></span> 电脑上的文件</td><td>不会被删除（微软帮助：重置不会丢失文件或数据）</td></tr>
<tr><td>同步连接</td><td>全部断开，包括个人版和工作版。重新打开 OneDrive 后会重新连上</td></tr>
<tr><td>OneDrive 的设置</td><td>恢复成默认值，例如通知、限速等要重新设置</td></tr>
<tr><td>选择文件夹（只同步部分文件夹）</td><td><b>要重新选</b>（微软帮助）</td></tr>
<tr><td>重新打开后</td><td>OneDrive 会把所有文件完整检查一遍，文件多时要一段时间</td></tr>
</table>''', ui=False)

write('ch53-04-重置后要重新做的', '''<table class="grid" style="width:760px;background:#fff">
<tr><th style="width:40px"></th><th>要检查、重新做的</th><th style="width:170px">在哪一章</th></tr>
<tr><td>□</td><td>任务栏有蓝色云朵，已登录工作账号</td><td>第 14 章</td></tr>
<tr><td>□</td><td>选择文件夹：只同步需要的文件夹</td><td>第 18 章</td></tr>
<tr><td>□</td><td>团队库还在同步（设置 → 帐户里有）</td><td>第 20 章</td></tr>
<tr><td>□</td><td>备份桌面、文档、图片的状态</td><td>第 19 章</td></tr>
<tr><td>□</td><td>通知：两项删除提醒是打开的</td><td>第 21 章 21.6 节</td></tr>
<tr><td>□</td><td>开机自动启动、限速、自动暂停</td><td>第 21 章</td></tr>
<tr><td>□</td><td>文件随选是"释放磁盘空间"</td><td>第 17 章 17.5 节</td></tr>
</table>''', ui=False)
