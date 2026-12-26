#!/usr/bin/env python3
# 第 42 章示意图：换电脑和离职交接
from mk import write
from share_ui import mail

write('ch42-01-换电脑的步骤', '''<div class="row-flex" style="width:880px;align-items:stretch">
<div class="card" style="flex:1"><h5><span class="ic i-pc"></span> 旧电脑 ZHANGSAN-PC</h5><div class="small" style="line-height:1.9">
<span class="badge b" style="width:18px;height:18px;font-size:11px">1</span> 确认「文件已同步」<br>
<span class="badge b" style="width:18px;height:18px;font-size:11px">2</span> 把 OneDrive 以外的工作文件放进 OneDrive<br>
<span class="badge b" style="width:18px;height:18px;font-size:11px">5</span> 新电脑没问题后：取消链接此电脑</div></div>
<div class="arrow-r">→</div>
<div class="card green" style="flex:1"><h5><span class="ic i-pc"></span> 新电脑 ZHANGSAN-NB</h5><div class="small" style="line-height:1.9">
<span class="badge" style="width:18px;height:18px;font-size:11px;background:#2f9e44">3</span> 登录 Office 和 OneDrive（第 13、14 章）<br>
<span class="badge" style="width:18px;height:18px;font-size:11px;background:#2f9e44">4</span> 文件自动出现；按第 15 章做第一天设置</div></div>
</div>''', ui=False)

write('ch42-02-离职交接清单', '''<table class="grid" style="width:880px;background:#fff">
<tr><th style="width:40px"></th><th style="width:260px">要做的事</th><th>怎么做</th></tr>
<tr><td>□</td><td>列出 OneDrive 里的工作文件</td><td>和主管一起确认哪些要交、交给谁</td></tr>
<tr><td>□</td><td>团队要用的文件移到团队库</td><td>网页版选中 → 移动到 → 选团队的 SharePoint「文档」（第 6 章 6.3 节）</td></tr>
<tr><td>□</td><td>交给某个同事的文件</td><td>共享给他「可以编辑」，或者请他复制到自己的 OneDrive</td></tr>
<tr><td>□</td><td>你共享出去、别人还在用的文件</td><td>移到团队库，告诉大家新位置（你的账号停用后旧链接会失效）</td></tr>
<tr><td>□</td><td>私人文件</td><td>自己拿走并从工作 OneDrive 删除（第 35 章 35.5 节）</td></tr>
<tr><td>□</td><td>电脑上 OneDrive 以外的工作文件</td><td>按公司要求交接，不要拷到私人设备</td></tr>
<tr><td>□</td><td><b>不要做</b></td><td style="color:#c50f1f">不要删除整个 OneDrive 或 OneDrive 文件夹；不要把工作文件拷到个人网盘</td></tr>
</table>''', ui=False)

write('ch42-03-主管收到的访问通知', mail('赵六 的 OneDrive 将在 30 天后被删除',
  '<div style="line-height:1.8">赵六 的帐户已被删除。你已获得访问其 OneDrive 的权限，以便保存需要的文件。<br>此 OneDrive 将在 <b>2027年1月26日</b> 后被删除。<br><span class="btn p" style="margin-top:6px">访问文件</span></div>',
  frm='SharePoint Online', to='王五 &lt;wangwu@sample.com.cn&gt;', tab='邮件 - 王五 - Outlook', width=640),
  note='同事离职、账号被删除后，他的主管可能收到这样的邮件，可以在保留期内进入他的 OneDrive 取走工作文件。邮件的标题和文字以实际收到的为准；公司也可能改成由 IT 统一处理。')

write('ch42-04-完全不用OneDrive时', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:200px">做法</th><th>效果</th><th style="width:220px">适合</th></tr>
<tr><td>取消链接此电脑</td><td>这台电脑不再同步，OneDrive 程序还在</td><td>大多数情况，先做这一步</td></tr>
<tr><td>再关闭开机启动</td><td>开机不再弹出 OneDrive 登录窗口</td><td>这台电脑长期不用 OneDrive</td></tr>
<tr><td>卸载 OneDrive</td><td>程序从电脑上删除，云上文件不受影响</td><td><b>公司电脑先问 IT</b>；个人电脑确实不用了</td></tr>
</table>''', ui=False)
