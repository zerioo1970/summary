#!/usr/bin/env python3
# 第 37 章示意图：共享时不让文件外泄的做法
from mk import write
from share_ui import link_settings, chip

write('ch37-01-最稳妥的链接设置', link_settings(scope='specific', allow_edit=False, block_dl=True, hl_scope='hl', hl_more='hl-o', show_extra=False),
      note='红框：链接对象选「特定人员」。橙框：取消「允许编辑」、勾选「阻止下载」。特定人员链接一般不能设到期日期和密码，用完后到「管理访问权限」里删除对方的权限。设置后点「应用」，再填写对方的名字或邮箱。')

write('ch37-02-链接发到哪里', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:250px">把链接发到哪里</th><th style="width:80px">行不行</th><th>原因</th></tr>
<tr><td>直接发给对方本人（共享窗口里填名字）</td><td class="center"><span class="ic i-check"></span></td><td>只有他收到；用「特定人员」时只有他能打开</td></tr>
<tr><td>邮件或企业微信单独发给对方</td><td class="center"><span class="ic i-check"></span></td><td>可以，但「组织内」「任何人」链接仍可能被转发</td></tr>
<tr><td>几十人、上百人的大群</td><td class="center"><span class="ic i-x"></span></td><td>群里的人都能点，还会被转发到别的群</td></tr>
<tr><td>公开网页、论坛、朋友圈</td><td class="center"><span class="ic i-x"></span></td><td>任何人都能看到链接；「任何人」链接等于把文件公开了</td></tr>
<tr><td>截图里带着链接或二维码</td><td class="center"><span class="ic i-x"></span></td><td>截图会到处传，链接跟着传</td></tr>
</table>''', ui=False)

write('ch37-03-敏感文件单独放', '''<div class="row-flex" style="width:820px">
<div class="card red" style="flex:1"><h5><span class="ic i-x"></span> 混在一起</h5><div style="line-height:2;font-size:13px">
<span class="ic i-folder-share"></span> 华东项目（共享给 8 人）<br>
<span style="padding-left:24px"><span class="ic i-word"></span> 项目方案.docx</span><br>
<span style="padding-left:24px"><span class="ic i-excel"></span> 报价单.xlsx</span><br>
<span style="padding-left:24px"><span class="ic i-excel"></span> <b>内部成本核算.xlsx</b> <span class="tag" style="font-size:11px">8 人都能看</span></span></div></div>
<div class="card green" style="flex:1"><h5><span class="ic i-check"></span> 分开放</h5><div style="line-height:2;font-size:13px">
<span class="ic i-folder-share"></span> 华东项目-共享（共享给 8 人）<br>
<span style="padding-left:24px"><span class="ic i-word"></span> 项目方案.docx</span><br>
<span style="padding-left:24px"><span class="ic i-excel"></span> 报价单.xlsx</span><br>
<span class="ic i-folder"></span> 华东项目-内部（专用）<br>
<span style="padding-left:24px"><span class="ic i-excel"></span> <b>内部成本核算.xlsx</b> <span class="tag g" style="font-size:11px">只有你</span></span></div></div>
</div>''', ui=False)

write('ch37-04-共享前先删敏感内容', '''<div class="row-flex" style="width:860px;align-items:center">
<div class="win" style="flex:1"><div class="wtitle" style="background:#107c41;height:30px;display:flex;align-items:center;padding:0 10px;color:#fff;font-size:12px">报价单-华东（内部）.xlsx</div>
<div style="padding:8px"><table class="grid" style="width:100%;font-size:12px"><tr><th>产品</th><th>报价</th><th class="hl">成本价</th><th class="hl">利润率</th></tr>
<tr><td>探头 A</td><td>12,000</td><td>7,800</td><td>35%</td></tr><tr><td>主机 B</td><td>85,000</td><td>61,200</td><td>28%</td></tr></table></div></div>
<div class="arrow-r">→</div>
<div class="win" style="flex:1"><div class="wtitle" style="background:#107c41;height:30px;display:flex;align-items:center;padding:0 10px;color:#fff;font-size:12px">报价单-华东（客户版）.xlsx</div>
<div style="padding:8px"><table class="grid" style="width:100%;font-size:12px"><tr><th>产品</th><th>报价</th></tr>
<tr><td>探头 A</td><td>12,000</td></tr><tr><td>主机 B</td><td>85,000</td></tr></table></div></div>
</div>''', note='左边是内部用的报价单，红框两列不能给客户看。先「保存副本」成客户版（第 28 章 28.4 节），删掉这两列，再共享客户版。')
