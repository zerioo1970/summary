#!/usr/bin/env python3
# 第 45 章示意图：空间快满了
from mk_odset import write, settings
from mk import browser
from odpage import od

content = '''<h3>帐户</h3>
<div class="blk"><span class="ic lg i-od-blue"></span><div class="tx"><b>张三</b><div class="sub">zhangsan@sample.com.cn · OneDrive - 示例科技</div></div><span class="btn">取消链接此电脑</span></div>
<div class="blk hl" style="display:block"><div style="display:flex;justify-content:space-between"><b>已使用 1,003 GB，共 1,024 GB（98%）</b><span class="ic i-warn"></span></div>
<div style="height:8px;background:#e5e5e5;border-radius:4px;margin-top:8px"><div style="width:98%;height:8px;background:#c50f1f;border-radius:4px"></div></div>
<div class="sub" style="margin-top:6px;color:#c50f1f">OneDrive 空间几乎已满。空间用完后，文件将无法同步。</div></div>'''
write('ch45-01-空间快满的提示', settings('acct', content),
      note='OneDrive 设置 → 帐户：红框里看已用空间。快满时任务栏云朵上还会出现黄色三角（第 16 章 16.3 节）。提示文字以实际为准。')

page = '''<div style="padding:18px 26px;background:#fff;font-size:13px">
<div style="font-size:20px;font-weight:600;margin-bottom:4px">存储指标</div>
<div class="small muted" style="margin-bottom:12px">张三的 OneDrive · 已使用 1,003 GB（共 1,024 GB）</div>
<table class="grid" style="width:100%"><tr><th>名称</th><th>总大小</th><th>占站点配额的百分比</th><th>上次修改时间</th></tr>
<tr class="hl"><td><span class="ic i-folder"></span> 展会视频素材</td><td>612 GB</td><td>59.8%</td><td>2026/10/12</td></tr>
<tr><td><span class="ic i-folder"></span> 项目资料</td><td>214 GB</td><td>20.9%</td><td>2026/12/26</td></tr>
<tr class="hl-o"><td><span class="ic i-folder"></span> Microsoft Teams Chat Files</td><td>96 GB</td><td>9.4%</td><td>2026/12/27</td></tr>
<tr><td><span class="ic i-folder"></span> 桌面</td><td>45 GB</td><td>4.4%</td><td>2026/12/28</td></tr>
<tr><td><span class="ic i-folder"></span> 报价</td><td>3 GB</td><td>0.3%</td><td>2026/12/28</td></tr></table></div>'''
write('ch45-02-存储指标', browser('https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/_layouts/15/storman.aspx', '存储指标', page, width=820),
      note='「存储指标」页面按文件夹列出占用的空间，一眼看出谁占得最多。红框：一个文件夹就占了将近六成。橙框：Teams 聊天里发出去的文件也存在你的 OneDrive 里，同样占空间。页面名称和位置以实际为准。')

head = '<tr><th>名称</th><th>修改时间</th><th class="hl">文件大小 ↓</th></tr>'
rows = ''.join(f'<tr><td><div class="namecell"><span class="ic {i}"></span>{n}</div></td><td>{t}</td><td>{s}</td></tr>' for i, n, t, s in
               [('i-file', '展会现场-全程录像.mp4', '10月12日', '38.6 GB'), ('i-file', '演示用虚拟机.vhdx', '9月03日', '25.0 GB'),
                ('i-zip', '设备软件安装包.zip', '8月21日', '6.2 GB'), ('i-ppt', '产品培训-完整版.pptx', '12月02日', '820 MB')])
write('ch45-03-按文件大小排序', od('<span>排序</span><span>视图</span>', '我的文件 › 展会视频素材', head + rows, body_h=280),
      note='打开占地方的文件夹，点「文件大小」列标题，按从大到小排序（红框），最大的文件排在最上面。')

recycle = '''<tr><th>名称</th><th>删除日期</th><th>大小</th></tr>
<tr><td><div class="namecell"><span class="ic i-folder"></span>旧项目资料</div></td><td>12月26日</td><td>18.2 GB</td></tr>
<tr><td><div class="namecell"><span class="ic i-file"></span>旧版视频.mp4</div></td><td>12月20日</td><td>12.4 GB</td></tr>'''
write('ch45-04-清空回收站', od('<span class="hl" style="padding:2px 8px">清空回收站</span>', '回收站', recycle, active='回收站', body_h=240),
      note='回收站里的文件也占空间。确认里面的东西都不要了，点「清空回收站」（红框）。清空后文件进入第二阶段回收站（第 9 章 9.3 节）。')

write('ch45-05-什么占你的空间', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:280px">内容</th><th style="width:130px">占你的空间吗</th><th>说明</th></tr>
<tr><td>我的文件里的文件</td><td><b>占</b></td><td>文件多大占多大</td></tr>
<tr><td>回收站（第一阶段）里的文件</td><td><b>占</b></td><td>清空回收站后才释放</td></tr>
<tr><td>文件的旧版本（版本历史）</td><td><b>占</b></td><td>大文件改得越多，旧版本越多，占得越多</td></tr>
<tr><td>Teams 聊天里发出去的文件</td><td><b>占</b></td><td>存在你 OneDrive 的「Microsoft Teams Chat Files」里</td></tr>
<tr><td>别人共享给你的文件</td><td>不占</td><td>占的是文件主人的空间</td></tr>
<tr><td>「添加到我的文件」的快捷方式</td><td>不占</td><td>同上（第 27 章）</td></tr>
<tr><td>同步下来的团队库</td><td>不占</td><td>占的是团队站点的空间</td></tr>
<tr><td>电脑上「释放空间」</td><td>不改变</td><td>只腾电脑硬盘，云上空间不变（第 31 章）</td></tr>
</table>''', ui=False)
