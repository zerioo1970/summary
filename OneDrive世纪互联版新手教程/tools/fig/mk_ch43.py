#!/usr/bin/env python3
# 第 43 章示意图：文件冲突
from mk_odset import write, explorer, n as tn, settings

tree = tn('OneDrive - 示例科技', 'i-od-blue', 0) + tn('报价', lv=1, cls='on')
rows = '''<tr><td><span class="ic i-excel"></span> 报价单.xlsx</td><td><span class="ic i-st-ok"></span></td><td>2026/12/28 10:20</td><td>Excel 工作表</td></tr>
<tr class="sel"><td class="hl"><span class="ic i-excel"></span> 报价单-ZHANGSAN-PC.xlsx</td><td><span class="ic i-st-ok"></span></td><td>2026/12/28 10:05</td><td>Excel 工作表</td></tr>
<tr><td><span class="ic i-pdf"></span> 合同模板.pdf</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/10 11:02</td><td>PDF 文件</td></tr>'''
write('ch43-01-带电脑名的副本', explorer('报价', '› OneDrive - 示例科技 › 报价', tree, rows, status='3 个项目'),
      note='红框：文件名后面多了「-ZHANGSAN-PC」（你的电脑名），这就是冲突副本。它和「报价单.xlsx」是同一个文件在两个地方被分别修改后的两个版本。')

write('ch43-02-冲突是怎么产生的', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:120px">时间</th><th><span class="ic i-pc"></span> 办公电脑 ZHANGSAN-PC</th><th><span class="ic i-od-blue"></span> 云上（网页版、同事）</th></tr>
<tr><td>9:00</td><td>报价单.xlsx：单价 12,000</td><td>报价单.xlsx：单价 12,000</td></tr>
<tr><td>9:30</td><td>坐高铁，<b>没网</b>，把单价改成 11,500 并保存</td><td>李四在网页版把数量改成 6 并保存</td></tr>
<tr><td>10:05</td><td colspan="2">电脑连上网。OneDrive 发现两边都改过，不知道该留哪个</td></tr>
<tr><td>结果</td><td colspan="2"><b>两个都留下</b>：云上的叫「报价单.xlsx」（李四改的），你电脑上的改名为「报价单-ZHANGSAN-PC.xlsx」（你改的）</td></tr>
</table>''', ui=False)

write('ch43-03-同步冲突的提示', '''<div style="position:relative;width:440px;height:290px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div style="padding:14px;line-height:1.7"><div style="display:flex;gap:10px"><span class="ic lg i-warn"></span><div><b>报价单.xlsx 存在同步冲突</b>
 <div class="small">此文件在此电脑和云中都有更改。</div></div></div>
 <div style="display:flex;gap:8px;justify-content:flex-end;margin-top:12px"><span class="btn hl-o">保留两者</span><span class="btn p hl">打开以合并</span></div></div>
 <div class="row small muted">最近活动</div>
 <div class="row"><span class="ic i-excel"></span><div>报价单.xlsx<div class="sub">需要注意 · 刚刚</div></div></div>
</div></div>''', note='Office 文件发生冲突时，OneDrive 可能先问你怎么办。红框：在 Office 里打开，把两边的修改合并成一份。橙框：保留两个文件，自己以后比较。提示和按钮文字以实际为准。')

content = '''<h3>同步和备份</h3>
<div class="sec">高级设置 <span style="font-size:10px">▲</span></div>
<div class="blk"><div class="tx"><b>文件协作</b><div class="sub">使用 Office 应用程序同步打开的 Office 文件</div></div><span class="tg"></span></div>
<div class="blk hl" style="display:block"><b>同步冲突</b><div class="sub" style="margin:4px 0 6px">当 Office 文件的同步发生冲突时</div>
<div style="line-height:2"><span class="rb on"></span> 让我选择合并更改或保留两个副本<br><span class="rb"></span> 始终保留两个副本（重命名此计算机上的副本）</div></div>'''
write('ch43-04-冲突的处理方式设置', settings('sync', content),
      note='OneDrive 设置 → 同步和备份 → 高级设置。红框：建议选「让我选择合并更改或保留两个副本」。这个设置只对 Word、Excel、PowerPoint 文件有效，而且要先打开上面的「文件协作」。选项文字以实际为准。')

write('ch43-05-Word比较两个文档', '''<div class="dlg" style="width:560px">
<h4>比较文档</h4>
<div class="row-flex" style="gap:12px">
<div style="flex:1"><div class="small">原文档</div><div class="hl" style="border:1px solid #888;padding:5px 8px">周报-第52周.docx</div></div>
<div style="flex:1"><div class="small">修订的文档</div><div class="hl-o" style="border:1px solid #888;padding:5px 8px">周报-第52周-ZHANGSAN-PC.docx</div></div></div>
<div class="small" style="margin-top:10px">比较结果会显示在一个新文档里，不同的地方用修订标记标出来。</div>
<div class="btns"><span class="btn p">确定</span><span class="btn">取消</span></div></div>''',
      note='Word 里：审阅 → 比较 → 比较。红框选云上的那份，橙框选带电脑名的那份，点「确定」，Word 会把两份的不同之处标出来。')
