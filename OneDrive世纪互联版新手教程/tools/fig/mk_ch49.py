#!/usr/bin/env python3
# 第 49 章示意图：同步慢
from mk_odset import write

write('ch49-01-同步进度', '''<div style="position:relative;width:440px;height:330px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-blue"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div class="status hl"><span class="ic lg i-st-sync"></span><div><b>正在上传 1,286 个文件</b><div class="small">剩余 3.4 GB · 约 25 分钟</div>
 <div style="height:6px;background:#e5e5e5;border-radius:3px;margin-top:6px;width:250px"><div style="width:35%;height:6px;background:#0f6cbd;border-radius:3px"></div></div></div></div>
 <div class="row small muted">最近活动</div>
 <div class="row hl-o"><span class="ic i-file"></span><div>展会现场-全程录像.mp4<div class="sub">正在上传 · 1.2 GB / 3.0 GB</div></div></div>
 <div class="row"><span class="ic i-excel"></span><div>报价单-华东.xlsx<div class="sub">已上传 · 刚刚</div></div></div>
</div></div>''', note='点任务栏云朵：红框是总进度（上传还是下载、多少个文件、剩多少）；橙框是正在传的大文件。剩余时间只是估计。文字以实际为准。')

write('ch49-02-小文件多比大文件慢', '''<div class="row-flex" style="width:820px">
<div class="card" style="flex:1"><h5>1 个 1 GB 的视频</h5><div class="small" style="line-height:1.8">OneDrive 只需要处理 1 个文件<br>时间主要花在传数据上<br>网速好时几分钟</div></div>
<div class="card orange" style="flex:1"><h5>10,000 个 100 KB 的小文件（合计 1 GB）</h5><div class="small" style="line-height:1.8">每个文件都要单独检查、上传、确认<br>大量时间花在"一个一个处理"上<br>可能要几十分钟到几个小时</div></div>
</div>''', ui=False)

write('ch49-03-正常和不正常', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:320px">情况</th><th style="width:110px">算正常吗</th><th>怎么办</th></tr>
<tr><td>第一次登录，几万个文件正在"处理更改"</td><td>正常</td><td>耐心等，可以几个小时；电脑别关机、别睡眠</td></tr>
<tr><td>放进去一大批小文件，进度慢</td><td>正常</td><td>等；以后打包或减少零碎文件</td></tr>
<tr><td>传一个几 GB 的大文件，进度在动</td><td>正常</td><td>等；或者在网络空闲时传</td></tr>
<tr><td>进度很久一点都不动</td><td><b>不正常</b></td><td>看是否暂停、出错（49.3 节、第 52 章）</td></tr>
<tr><td>只有在公司网络慢，回家就快</td><td><b>要找 IT</b></td><td>公司网络或代理的问题（49.4 节）</td></tr>
<tr><td>一个很小的文件也传了很久</td><td><b>不正常</b></td><td>文件可能被占用或出错（第 52 章）</td></tr>
</table>''', ui=False)
