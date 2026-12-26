#!/usr/bin/env python3
# 第 48 章示意图：资源管理器里的显示问题
from mk_odset import write, explorer, n as tn

tree = ('<div class="n hl-o"><span class="ic i-od-white"></span> OneDrive - Personal</div>' +
        '<div class="n hl on"><span class="ic i-od-blue"></span> OneDrive - 示例科技</div>' +
        '<div class="n hl-b"><span class="ic i-od-blue"></span> OneDrive - 示例科技 (2)</div>' + tn('此电脑', 'i-pc'))
rows = '''<tr><td><span class="ic i-folder"></span> 报价</td><td><span class="ic i-st-ok"></span></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 周报</td><td><span class="ic i-st-cloud"></span></td><td>2026/12/19 17:05</td><td>文件夹</td></tr>'''
write('ch48-01-左侧有几个OneDrive', explorer('OneDrive - 示例科技', '› OneDrive - 示例科技', tree, rows, status='2 个项目'),
      note='红框：正在用的工作 OneDrive。橙框：个人版（白色云朵），登录过个人账号才有（第 12 章）。蓝色虚线框：重新登录或重装后残留的旧入口，点开是空的或者提示找不到位置（48.1 节）。')

menu = '''<div class="menu abs" style="left:330px;top:92px;width:240px"><div class="mi">超大图标</div><div class="mi">大图标</div><div class="mi">列表</div><div class="mi on">详细信息</div><div class="sep"></div>
<div class="mi on hl">显示 ▶</div></div>
<div class="menu abs" style="left:575px;top:244px;width:220px"><div class="mi hl-o">√ 导航窗格</div><div class="mi">详细信息窗格</div><div class="mi">预览窗格</div><div class="sep"></div><div class="mi">隐藏的项目</div></div>'''
body = '''<div class="win ex" style="width:860px;position:relative">
 <div class="tb"><div class="t"><span class="ic i-folder"></span>文档</div><div class="ctl"><span>—</span><span>□</span><span>×</span></div></div>
 <div class="addrrow"><span>←</span><span>→</span><span>↑</span><div class="path">› 此电脑 › 文档</div><div class="srch">搜索</div></div>
 <div class="ribbon"><span>⊕ 新建</span><span>剪切</span><span>复制</span><span>粘贴</span><span>排序</span><span class="hl" style="padding:0 6px">查看</span></div>
 <div style="height:300px;padding:10px 20px;font-size:13px;color:#555">（左侧的导航窗格不见了，只剩文件列表）</div>''' + menu + '</div>'
write('ch48-02-找回左侧导航窗格', body, note='资源管理器顶部点「查看」→「显示」→ 勾选「导航窗格」（橙框）。左侧的「OneDrive - 示例科技」就会回来。')

write('ch48-03-文件夹显示为空的原因', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:300px">原因</th><th>怎么看出来</th><th style="width:220px">处理</th></tr>
<tr><td>这个文件夹在「选择文件夹」里没勾选</td><td>网页版里有内容，电脑上的文件夹是空的或者看不到</td><td>设置 → 帐户 → 选择文件夹，勾上（第 18 章）</td></tr>
<tr><td>OneDrive 还在准备文件列表</td><td>任务栏云朵显示"正在处理更改"之类</td><td>等它完成</td></tr>
<tr><td>打开的是不再同步的旧文件夹</td><td>文件夹的「状态」列没有图标</td><td>打开正在同步的那个（48.1 节）</td></tr>
<tr><td>OneDrive 没运行或没登录</td><td>任务栏没有蓝色云朵，或者是灰色的</td><td>打开 OneDrive 并登录（第 16 章问题 4）</td></tr>
<tr><td>文件被移走或删除了</td><td>网页版里也没有</td><td>搜索、查回收站（第 33 章）</td></tr>
</table>''', ui=False)
