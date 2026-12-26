#!/usr/bin/env python3
# 第 57 章示意图：什么时候找 IT 以及报修要提供的信息
from mk_ch10_13_ui import W, settings
import mk_odset

W('ch57-01-截图工具', '''<div style="position:relative;width:760px;height:330px;background:#7f8c99;border-radius:8px;overflow:hidden">
<div class="abs" style="left:250px;top:10px;background:#fff;border-radius:8px;box-shadow:0 4px 12px rgba(0,0,0,.3);display:flex;gap:16px;padding:8px 14px;font-size:13px">
<span class="hl" style="padding:0 6px">□ 矩形</span><span>窗口</span><span>全屏</span><span>任意形状</span><span>×</span></div>
<div class="abs" style="left:150px;top:80px;width:420px;height:200px;border:2px solid #fff;background:rgba(255,255,255,.35)"><div style="margin:70px auto;text-align:center;color:#fff;font-size:14px">按住鼠标左键拖出要截的区域</div></div>
</div>''', note='按 Win + Shift + S，屏幕变暗，上方出现截图工具栏。选「矩形」（红框），按住鼠标左键拖出要截的范围。截好的图已经复制好了，在聊天窗口、邮件里按 Ctrl + V 就能粘贴。')

content = '''<h3>关于</h3>
<div class="blk hl" style="display:block"><b>Microsoft OneDrive</b><div class="sub" style="margin-top:4px">版本 25.231.1130.0002（64 位）</div></div>
<div class="blk" style="display:block"><b>帐户</b><div class="sub">zhangsan@sample.com.cn · OneDrive - 示例科技</div></div>
<div class="blk" style="display:block"><div class="sub" style="color:#0067b8">隐私和 Cookie　·　第三方声明</div></div>'''
mk_odset.write('ch57-02-OneDrive版本号', mk_odset.settings('about', content), note='OneDrive 设置 → 关于：红框里是版本号（这里的数字是示例）。报修时把它告诉 IT。')

content = '''<div class="crumb">系统 › 系统信息</div>
<div class="blk hl"><span class="ic lg i-pc"></span><div class="t"><b>ZHANGSAN-PC</b><div class="small">设备名称</div></div><span class="btn">重命名这台电脑</span></div>
<div class="blk" style="display:block"><b>Windows 规格</b><div class="small" style="line-height:1.9;margin-top:4px">版本　Windows 11 专业版<br><span class="hl-o" style="padding:0 4px">版本号　25H2</span><br>操作系统版本　26200.xxxx</div></div>'''
W('ch57-03-电脑名和Windows版本', settings('系统', '', content), note='设置 → 系统 → 系统信息：红框是电脑名，橙框是 Windows 版本。报修时 IT 常会问这两项（这里的数字是示例）。')

W('ch57-04-报修模板', '''<div class="card blue" style="width:700px;line-height:1.9;font-size:13px">
<h5>OneDrive 报修（示例）</h5>
<table class="grid" style="width:100%;background:#fff">
<tr><th style="width:150px">姓名、部门</th><td>张三，销售部</td></tr>
<tr><th>账号</th><td>zhangsan@sample.com.cn</td></tr>
<tr><th>电脑名</th><td>ZHANGSAN-PC</td></tr>
<tr><th>发生了什么</th><td>OneDrive 提示无法同步，「报价」文件夹里的文件都是红叉</td></tr>
<tr><th>从什么时候开始</th><td>12 月 29 日上午 10 点左右</td></tr>
<tr><th>错误提示</th><td>"连接到 OneDrive 时出现问题" 错误代码 0x8004de40（截图附后）</td></tr>
<tr><th>影响的文件</th><td>C:\\Users\\zhangsan\\OneDrive - 示例科技\\报价</td></tr>
<tr><th>已经试过</th><td>退出再打开 OneDrive；重启电脑；手机热点下正常，公司网络下不行</td></tr>
<tr><th>版本</th><td>OneDrive 25.231.xxxx；Windows 11 25H2</td></tr>
<tr><th>急不急</th><td>今天下午要给客户发报价，比较急</td></tr>
</table></div>''', ui=False)
