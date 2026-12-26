#!/usr/bin/env python3
# 第 50 章示意图：排查故障的基本顺序
from mk import write

steps = [('1', '看任务栏云朵', '颜色、有没有红叉、暂停、黄色三角'), ('2', '打开弹出窗口', '哪个文件出错、红字写的原因'),
         ('3', '到网页上看', '文件在不在云上、是不是最新'), ('4', '重启 OneDrive', '退出再打开'), ('5', '重启电脑', '解决大部分临时问题')]
cards = ''.join(f'<div class="card" style="flex:1;text-align:center"><span class="badge b">{a}</span><h5 style="margin-top:6px">{b}</h5><div class="small">{c}</div></div>' + ('<div class="arrow-r">→</div>' if a != '5' else '') for a, b, c in steps)
write('ch50-01-五步排查', f'<div class="row-flex" style="width:900px;align-items:center">{cards}</div><div class="note" style="width:900px;margin-top:10px">每一步都先看结果：问题解决了就停下；没解决再做下一步。五步都做完还不行，按第 51–56 章找对应的故障，或者找 IT（第 57 章）。</div>', ui=False)

write('ch50-02-记下这些信息', '''<table class="grid" style="width:760px;background:#fff">
<tr><th style="width:200px">记下什么</th><th>怎么记</th></tr>
<tr><td>出问题的时间</td><td>大概几点开始的</td></tr>
<tr><td>任务栏云朵的样子</td><td>截图（Win + Shift + S，第 57 章 57.3 节）</td></tr>
<tr><td>弹出窗口里的红字</td><td>截图，或者一字不差地抄下来</td></tr>
<tr><td>出问题的文件</td><td>文件名和所在的文件夹</td></tr>
<tr><td>已经试过的步骤</td><td>例如"已重启 OneDrive、已重启电脑"</td></tr>
</table>''', ui=False)
