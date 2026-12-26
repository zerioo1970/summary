#!/usr/bin/env python3
# 第 32 章示意图：防止电脑上的文件被误删
from mk import write
from share_ui import share_dialog, chip

write('ch32-01-文件被删的五个来源', '''<div style="width:880px">
<div class="row-flex">
<div class="card orange" style="flex:1"><h5><span class="badge o">1</span> 别处的删除同步过来</h5><div class="small">你在网页上、家里电脑上、旧电脑上删了，这台电脑也跟着删</div></div>
<div class="card orange" style="flex:1"><h5><span class="badge o">2</span> 同事删除</h5><div class="small">你共享给同事「可以编辑」的文件夹，同事整理时删了</div></div>
<div class="card orange" style="flex:1"><h5><span class="badge o">3</span> 自己误操作</h5><div class="small">选错了文件按 Delete；把文件夹拖到 D 盘；腾 C 盘时按了删除</div></div>
</div>
<div class="row-flex" style="margin-top:12px">
<div class="card red" style="flex:1"><h5><span class="badge">4</span> 病毒、勒索软件</h5><div class="small">电脑中毒，文件被删除或加密成乱码，同步把坏文件传到云上</div></div>
<div class="card red" style="flex:1"><h5><span class="badge">5</span> 清理软件</h5><div class="small">"清理加速"类软件把 OneDrive 里的文件当垃圾删掉</div></div>
<div class="card gray" style="flex:1"><h5>共同点</h5><div class="small">不管从哪里删，<b>同步会把删除带到所有地方</b>（第 29 章）</div></div>
</div></div>''', ui=False)

write('ch32-02-共享时给可以查看', share_dialog('2026年客户名单.xlsx', to_html=chip('王五'), perm='可以查看', hl_perm='hl', msg='王五经理，客户名单请查阅。'),
      note='只需要看的人，共享时把权限选成「可以查看」（红框）。能查看的人不能删除、不能修改你的文件。')

write('ch32-03-同步不是备份', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:200px">发生了什么</th><th>同步（OneDrive）会怎样</th><th>备份（另外存一份）会怎样</th></tr>
<tr><td>误删了一个文件夹</td><td>删除同步到所有地方；回收站里 93 天内能找回</td><td>备份里还有</td></tr>
<tr><td>把报价改错了并保存</td><td>改错的版本同步到所有地方；版本历史能找回</td><td>备份里是改之前的</td></tr>
<tr><td>中了勒索病毒，文件被加密</td><td>被加密的文件同步到云上；要整体还原（第 34 章）</td><td>备份里是好的（备份盘没连着电脑时）</td></tr>
<tr><td>过了半年才发现文件没了</td><td><b>超过 93 天，回收站里也没了</b></td><td>备份里还有</td></tr>
</table>''', ui=False)

write('ch32-04-定期留一份的做法', '''<div class="row-flex" style="width:860px;align-items:center">
<div class="card" style="flex:1;text-align:center"><span class="badge b">1</span><div class="small" style="margin-top:6px">每月最后一个工作日<br>选出真正重要的文件</div></div>
<div class="arrow-r">→</div>
<div class="card" style="flex:1;text-align:center"><span class="badge b">2</span><div class="small" style="margin-top:6px">先设为「始终保留在此设备上」<br>等下载完</div></div>
<div class="arrow-r">→</div>
<div class="card" style="flex:1;text-align:center"><span class="badge b">3</span><div class="small" style="margin-top:6px"><b>复制</b>到公司规定的位置<br>（不是剪切）</div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1;text-align:center"><span class="badge" style="background:#2f9e44">4</span><div class="small" style="margin-top:6px">文件夹名带日期<br>例如「重要资料-2026-12」</div></div>
</div><div class="note" style="width:860px;margin-top:10px">"公司规定的位置"按 IT 的要求，例如公司的共享盘、团队文档库或 IT 发的加密移动硬盘。<b>不要</b>复制到个人网盘、个人 OneDrive。</div>''', ui=False)
