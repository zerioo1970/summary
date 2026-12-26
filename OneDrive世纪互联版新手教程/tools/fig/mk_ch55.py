#!/usr/bin/env python3
# 第 55 章示意图：网络问题
from mk_odset import write

write('ch55-01-无法连接的提示', '''<div style="position:relative;width:440px;height:250px;background:#dfe6ee;border:1px solid #ccc;border-radius:8px">
<div class="flyout abs" style="left:30px;top:16px">
 <div class="fh"><span class="ic i-od-gray"></span><span class="nm">OneDrive - 示例科技</span><span class="ic i-gear"></span></div>
 <div style="padding:14px;line-height:1.7" class="hl"><div style="display:flex;gap:10px"><span class="ic lg i-warn"></span><div><b>未连接</b>
 <div class="small">OneDrive 无法连接到服务器。请检查你的 Internet 连接，OneDrive 会自动重试。</div></div></div></div>
</div></div>''', note='OneDrive 连不上服务器时的提示（红框）。文字以实际为准。')

write('ch55-02-用浏览器测试', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:60px">顺序</th><th style="width:330px">在 Edge 里打开</th><th>打不开说明什么</th></tr>
<tr><td class="center">1</td><td>任意一个常用网站（例如公司官网、新闻网站）</td><td>电脑完全没网：检查网线、Wi-Fi</td></tr>
<tr><td class="center">2</td><td>https://portal.partner.microsoftonline.cn</td><td>世纪互联的登录服务连不上：公司网络限制或者服务故障</td></tr>
<tr><td class="center">3</td><td>你的 OneDrive：https://sample-my.sharepoint.cn</td><td>OneDrive 服务连不上：公司网络限制 sharepoint.cn，或者服务故障</td></tr>
<tr><td class="center">4</td><td>换手机热点，再打开第 2、3 个</td><td>热点能打开、公司网络不能：<b>公司网络的问题，找 IT</b></td></tr>
</table>''', ui=False)

write('ch55-03-数据经过哪些地方', '''<div style="width:860px">
<div class="row-flex" style="align-items:center">
<div class="card" style="flex:1;text-align:center"><span class="ic lg i-pc"></span><h5>你的电脑</h5><div class="small">OneDrive 客户端</div></div>
<div class="arrow-r">→</div>
<div class="card orange" style="flex:1;text-align:center"><h5>公司网络</h5><div class="small">代理服务器、防火墙、上网行为管理</div></div>
<div class="arrow-r">→</div>
<div class="card gray" style="flex:1;text-align:center"><h5>VPN（如果开着）</h5><div class="small">有的 VPN 会把流量绕到别处</div></div>
<div class="arrow-r">→</div>
<div class="card blue" style="flex:1;text-align:center"><span class="ic lg i-od-blue"></span><h5>世纪互联机房</h5><div class="small">*.sharepoint.cn 等</div></div>
</div>
<div class="note" style="margin-top:10px">中间任何一处拦截、限速，OneDrive 都会连不上或者很慢。橙色的公司网络部分由 IT 管理，普通员工改不了。</div></div>''', ui=False)

write('ch55-04-要放行的网址', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:320px">网址（域名）</th><th>用途</th></tr>
<tr><td><b>*.sharepoint.cn</b></td><td>OneDrive 和团队文件库本身</td></tr>
<tr><td><b>login.partner.microsoftonline.cn</b>、<b>*.partner.microsoftonline.cn</b>、*.microsoftonline.cn</td><td>登录</td></tr>
<tr><td>*.msauth.cn、*.msftauth.cn 等</td><td>登录页面用到的资源</td></tr>
<tr><td>*.windowsazure.cn、*.chinacloudapi.cn</td><td>账号、安全信息等公共服务</td></tr>
<tr><td>*.partner.officewebapps.cn、公司名.officewebapps.cn</td><td>在网页里打开 Word、Excel</td></tr>
<tr><td>*.wns.windows.com</td><td>同步时的通知</td></tr>
</table><div class="small" style="margin-top:6px;width:860px">完整、最新的清单以微软官方文档《URLs and IP address ranges for Microsoft 365 operated by 21Vianet》为准（链接见正文），交给 IT 时请附上这个链接。</div>''', ui=False)
