#!/usr/bin/env python3
# 第 44 章示意图：文件名、路径和大小的限制
from mk_odset import write, explorer, n as tn

write('ch44-01-文件名不合法的红叉', '''<div style="position:relative;width:440px;height:300px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div class="status"><span class="ic lg i-st-err"></span><div><b>有 2 个项目无法同步</b></div></div>
 <div class="row hl"><span class="ic i-st-err"></span><div>会议纪要?.txt<div class="sub" style="color:#c50f1f">文件名包含无效字符</div></div></div>
 <div class="row hl-o"><span class="ic i-st-err"></span><div>2026年度华东区三家医院超声设备…<div class="sub" style="color:#c50f1f">路径太长</div></div></div>
</div></div>''', note='点任务栏云朵，带红叉的文件下面写着原因。红框：文件名里有「?」。橙框：路径太长。提示文字以实际为准。')

write('ch44-02-不能用的字符和名字', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:200px">限制</th><th>具体内容</th><th style="width:250px">改成什么</th></tr>
<tr><td><b>不能用的字符</b></td><td style="font-size:16px"><b>" * : &lt; &gt; ? / \\ |</b></td><td>换成 - 或 _，或者用中文全角符号（例如全角的"？""："）</td></tr>
<tr><td>尽量别用的字符</td><td><b># %</b>（某些情况下同步团队库会出问题）</td><td>写成"号""百分之"或删掉</td></tr>
<tr><td><b>不能用的名字</b></td><td>CON、PRN、AUX、NUL、COM0–COM9、LPT0–LPT9、.lock、desktop.ini、_vti_</td><td>换一个名字</td></tr>
<tr><td>不能用的开头</td><td>以 <b>~$</b> 开头（Office 临时文件用的）</td><td>去掉开头的 ~$</td></tr>
<tr><td>开头、结尾的空格和点</td><td>例如「 报价单.xlsx」「报价单.xlsx 」「报价单.」</td><td>去掉开头、结尾的空格和点</td></tr>
</table>''', ui=False)

write('ch44-03-路径长度是怎么算的', '''<div style="width:880px">
<div class="card" style="font-family:monospace;font-size:13px;line-height:1.8;word-break:break-all">
<span style="background:#dcebfb">C:\\Users\\zhangsan\\OneDrive - 示例科技\\</span><span style="background:#fff0c2">项目资料\\2026年度\\华东区\\三家医院超声设备更新项目\\投标阶段\\技术方案\\第二轮修改\\</span><span style="background:#ffe1e1">2026年度华东区三家医院超声设备更新项目技术方案第二轮修改稿（张三）.docx</span></div>
<div class="row-flex" style="margin-top:8px;font-size:12px">
<div style="flex:1"><span style="display:inline-block;width:12px;height:12px;background:#dcebfb"></span> OneDrive 文件夹本身（一般 30–40 个字符）</div>
<div style="flex:1"><span style="display:inline-block;width:12px;height:12px;background:#fff0c2"></span> 你建的一层层文件夹</div>
<div style="flex:1"><span style="display:inline-block;width:12px;height:12px;background:#ffe1e1"></span> 文件名（包括扩展名）</div></div>
<div class="note" style="margin-top:10px">每个字（汉字、字母、空格、\\）都算 1 个字符。在电脑上，资源管理器和很多程序要求整个路径不超过 <b>260</b> 个字符；云上的路径不能超过 <b>400</b> 个字符。上面这个例子已经有 119 个字符，再多几层、文件名再长一点就会超。</div></div>''', ui=False)

tree = tn('OneDrive - 示例科技', 'i-od-blue', 0) + tn('项目资料', lv=1, cls='on')
rows = '''<tr class="sel"><td><span class="ic i-file"></span> <span style="border:1px solid #0f6cbd;padding:1px 4px;background:#fff">会议纪要-12月28日.txt</span></td><td><span class="ic i-st-sync"></span></td><td>2026/12/28 14:06</td><td>文本文档</td></tr>'''
write('ch44-04-按F2改名', explorer('项目资料', '› OneDrive - 示例科技 › 项目资料', tree, rows, status='已选择 1 个项目'),
      note='选中文件，按 F2（或右键 → 重命名），把「?」改掉，按回车。改完后状态变成两个蓝色箭头，开始同步。')

write('ch44-05-减少文件夹层级', '''<div class="row-flex" style="width:860px">
<div class="card red" style="flex:1"><h5><span class="ic i-x"></span> 层太多、名字太长</h5><div class="small" style="line-height:1.8;font-family:monospace">项目资料\\<br>　2026年度\\<br>　　华东区\\<br>　　　三家医院超声设备更新项目\\<br>　　　　投标阶段\\<br>　　　　　技术方案\\<br>　　　　　　第二轮修改\\<br>　　　　　　　2026年度华东区三家医院超声设备更新项目技术方案第二轮修改稿（张三）.docx</div></div>
<div class="card green" style="flex:1"><h5><span class="ic i-check"></span> 合并层级、名字简短</h5><div class="small" style="line-height:1.8;font-family:monospace">项目资料\\<br>　2026华东超声更新\\<br>　　投标-技术方案\\<br>　　　技术方案-第二轮-张三.docx</div></div>
</div>''', ui=False)
