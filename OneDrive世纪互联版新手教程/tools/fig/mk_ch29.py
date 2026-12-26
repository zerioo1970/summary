#!/usr/bin/env python3
# 第 29 章示意图：弄清楚删除会影响哪里
from mk_ch10_13_ui import W
Y = '<span class="ic i-check"></span>'
N = '<span class="ic i-x"></span>'

# 01 在哪里删 → 影响哪里
rows = [('在<b>这台电脑</b>的 OneDrive 文件夹里删除', N+' 删除', N+' 删除', N+' 看不到了', '你的 OneDrive 回收站（文件已下载的，电脑回收站里也有）'),
        ('在 <b>OneDrive 网页版</b>里删除', N+' 删除', N+' 删除', N+' 看不到了', '你的 OneDrive 回收站'),
        ('在你的<b>另一台电脑</b>上删除', N+' 删除', N+' 删除', N+' 看不到了', '你的 OneDrive 回收站'),
        ('<b>同事</b>在你共享给他（可以编辑）的文件夹里删除', N+' 删除', N+' 删除', N+' 看不到了', '<b>你的</b> OneDrive 回收站，删除者显示同事'),
        ('你在<b>同事共享给你</b>的文件夹（快捷方式）里删除', N+' 删除', N+' 删除（文件是同事的）', N+' 同事和其他人都看不到了', '<b>同事的</b> OneDrive 回收站'),
        ('在同步下来的<b>团队文件库</b>（SharePoint、Teams 文件）里删除', N+' 删除', N+' 删除（文件是团队的）', N+' 整个团队都看不到了', '团队站点的回收站')]
t = '<table class="grid" style="width:900px;background:#fff"><tr><th style="width:250px">在哪里删除</th><th>你电脑上的那份</th><th>云上的那份</th><th>共享的人</th><th style="width:210px">删掉的文件去了哪里</th></tr>'
for r in rows:
    t += '<tr>' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>'
t += '</table><div class="note" style="width:900px;margin-top:10px">记住一句话：<b>在任何一处删除，所有同步的地方都会跟着删除。</b>能找回的地方是回收站（第 9 章、第 33 章）。</div>'
W('ch29-01-在哪里删除影响哪里', t, ui=False)

# 02 四种操作对比
ops = [('<span class="ic i-trash"></span> 删除', '按 Delete，或右键 → 删除', N+' 消失', N+' 删除（进回收站）', '文件确实不要了'),
       ('<span class="ic i-st-cloud"></span> 释放空间', '右键 → 释放空间', '只剩名字（蓝色云朵）', Y+' 保留', 'C 盘满了，文件还要留着（第 31 章）'),
       ('<span class="ic i-folder"></span> 取消勾选文件夹', 'OneDrive 设置 → 帐户 → 选择文件夹', '整个文件夹从电脑上隐藏', Y+' 保留', '这台电脑用不到某个文件夹（第 18 章）'),
       ('<span class="ic i-pc"></span> 移出 OneDrive 文件夹', '剪切到 D 盘等别处（跨盘直接拖动是复制）', '文件到了新位置，不再同步', N+' 删除（进回收站）', '只想留在电脑上，不要云上的（第 30 章）')]
t = '<table class="grid" style="width:900px;background:#fff"><tr><th style="width:170px">操作</th><th style="width:200px">怎么做</th><th>电脑上</th><th>云上</th><th style="width:220px">什么时候用</th></tr>'
for r in ops:
    t += '<tr>' + ''.join(f'<td>{c}</td>' for c in r) + '</tr>'
t += '</table>'
W('ch29-02-四种操作的区别', t, ui=False)

# 03 已删除的文件将从所有位置删除
W('ch29-03-从所有位置删除的提示', '''<div class="dlg" style="width:500px">
<h4><span class="ic i-od-blue"></span> 已删除的文件将从所有位置删除</h4>
<div>你从 OneDrive 中删除的文件也会从你的其他设备和 OneDrive 网站中删除。</div>
<div class="small" style="margin-top:8px">如果需要，可以在 OneDrive 网站的回收站中还原已删除的文件。</div>
<div style="margin-top:14px"><span class="chk"></span>不再显示此消息</div>
<div class="btns"><span class="btn">转到回收站</span><span class="btn p hl">确定</span></div></div>''',
  note='在电脑的 OneDrive 文件夹里第一次删除文件时可能出现。它只是告诉你"删除会同步到所有地方"。点「确定」继续，文件已经被删除；删错了去网页版回收站还原。提示文字以实际为准。')

# 04 大量删除提醒
W('ch29-04-大量删除的提醒', '''<div style="position:relative;width:440px;height:380px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div style="padding:14px;line-height:1.7"><div style="display:flex;gap:10px"><span class="ic lg i-warn"></span><div><b>最近从你的 OneDrive 中删除了许多文件</b>
 <div class="small">从此电脑中删除的 128 个文件也将从云中删除。要还原这些文件吗?</div></div></div>
 <div style="display:flex;gap:8px;justify-content:flex-end;margin-top:12px"><span class="btn hl-o">删除文件</span><span class="btn p hl">还原文件</span></div></div>
 <div class="row small muted">最近活动</div>
 <div class="row"><span class="ic i-folder"></span><div>项目资料<div class="sub">已删除 128 个项目 · 刚刚</div></div></div>
</div></div>''',
  note='一次删除很多文件时，OneDrive 会先停下来问你。红框「还原文件」：把刚删除的文件恢复回来，误删时点它。橙框「删除文件」：确认要从云上删除。不确定时选「还原文件」。按钮文字以实际为准。')

# 05 删掉的文件去了哪里
W('ch29-05-删掉的文件去了哪里', '''<div class="row-flex" style="width:880px">
<div class="card" style="flex:1"><h5><span class="ic i-trash"></span> 电脑的回收站</h5><div class="small" style="line-height:1.8">只有在<b>这台电脑上</b>删除、<b>已下载</b>在电脑上的文件才进这里<br>蓝色云朵的文件、在别处删除的文件<b>不进</b></div></div>
<div class="card blue" style="flex:1"><h5><span class="ic i-od-blue"></span> OneDrive 网页版回收站</h5><div class="small" style="line-height:1.8">你的 OneDrive 里的文件，不管在哪里被谁删除，<b>都进这里</b><br>保留 93 天（第 9 章）</div></div>
<div class="card green" style="flex:1"><h5><span class="ic i-sp"></span> 团队站点的回收站</h5><div class="small" style="line-height:1.8">团队文件库（SharePoint、Teams 文件）里删除的，进团队站点的回收站<br>有权限的成员都能还原</div></div>
</div>''', ui=False)
