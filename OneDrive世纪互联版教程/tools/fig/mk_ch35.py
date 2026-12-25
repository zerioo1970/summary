#!/usr/bin/env python3
# 第 35 章示意图：谁能看到我 OneDrive 里的文件
from mk import write
from share_ui import od_page

rows = [('i-folder', '报价', ['12月20日', '张三', '<span class="ic i-st-share"></span> 已共享'], False),
        ('i-folder', '周报', ['12月19日', '张三', '专用'], False),
        ('i-excel', '2026年客户名单.xlsx', ['12月22日', '张三', '<span class="ic i-st-share"></span> 已共享'], True),
        ('i-word', '产品介绍.docx', ['12月18日', '张三', '专用'], False),
        ('i-pdf', '合同模板.pdf', ['12月10日', '张三', '专用'], False)]
pane = '''<b>2026年客户名单.xlsx</b><div class="hl" style="margin-top:10px;padding:6px"><div class="small muted">有访问权限</div>
<div style="display:flex;gap:4px;margin:6px 0"><span class="av s" style="width:26px;height:26px;border-radius:50%;background:#c7e0f4;display:inline-flex;align-items:center;justify-content:center;font-size:10px">张</span><span style="width:26px;height:26px;border-radius:50%;background:#ffe1c4;display:inline-flex;align-items:center;justify-content:center;font-size:10px">李</span><span style="width:26px;height:26px;border-radius:50%;background:#e1f3e1;display:inline-flex;align-items:center;justify-content:center;font-size:10px">王</span></div>
<div class="small" style="color:#0067b8">管理访问权限</div></div>
<div class="small" style="margin-top:12px;line-height:1.8">修改时间 12月22日<br>大小 86 KB</div>'''
page = od_page(rows, pane=pane)
page = page.replace('<th>共享</th>', '<th class="hl-o">共享</th>')
write('ch35-01-共享列和有访问权限', page,
      note='橙框「共享」列：「专用」表示只有你能看到，「已共享」表示别人也能看到。选中文件点右上角 ⓘ，红框「有访问权限」列出能看到它的人。列名和样式以实际为准。')

write('ch35-02-哪些人可能看到', '''<div style="width:860px">
<div class="center" style="margin-bottom:12px"><div class="card blue" style="display:inline-block;width:360px"><span class="ic lg i-excel"></span><h5>你 OneDrive 里的一个文件</h5><div class="small">默认：只有你自己能看到</div></div></div>
<div class="row-flex">
<div class="card orange" style="flex:1"><h5><span class="badge o">1</span> 你直接共享的人</h5><div class="small">共享时输入了名字的同事、客户</div></div>
<div class="card orange" style="flex:1"><h5><span class="badge o">2</span> 文件夹共享的人</h5><div class="small">文件所在的文件夹共享给了谁，谁就能看到它（继承）</div></div>
<div class="card orange" style="flex:1"><h5><span class="badge o">3</span> 拿到链接的人</h5><div class="small">「组织内」「任何人」链接被转发后，拿到的人都能打开</div></div>
<div class="card gray" style="flex:1"><h5><span class="badge" style="background:#868e96">4</span> 公司授权的管理员</h5><div class="small">按公司制度，在离职交接、调查等情况下</div></div>
</div></div>''', ui=False)

write('ch35-03-管理员能做什么', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:280px">问题</th><th>回答</th></tr>
<tr><td>IT 平时会不会翻看我的文件？</td><td>正常情况下不会。管理员默认<b>不在</b>你的文件访问名单里</td></tr>
<tr><td>技术上 IT 能不能看到？</td><td><b>能</b>。管理员可以给自己加上访问权限，或者用合规工具搜索公司账号里的内容</td></tr>
<tr><td>什么情况下会看？</td><td>按公司制度：离职交接、法律或审计要求、安全事件调查等</td></tr>
<tr><td>看了会不会有记录？</td><td>管理员的这类操作一般会留下审计记录，由公司制度约束</td></tr>
<tr><td>我该怎么想？</td><td>工作账号属于公司，<b>里面的东西都按工作资料对待</b>，私人的东西不要放进来</td></tr>
</table>''', ui=False)

write('ch35-04-不该放进工作OneDrive的东西', '''<table class="grid" style="width:840px;background:#fff">
<tr><th style="width:240px">不该放的</th><th>为什么</th><th style="width:220px">放哪里</th></tr>
<tr><td>身份证、户口本、银行卡照片</td><td>属于个人敏感信息；离职后拿不回；公司在必要时能看到</td><td>自己的私人设备</td></tr>
<tr><td>家庭照片、孩子的资料</td><td>同上；还占用公司空间</td><td>个人 OneDrive 或家里电脑</td></tr>
<tr><td>体检报告、病历</td><td>健康信息很敏感</td><td>自己保管</td></tr>
<tr><td>私人求职简历</td><td>不言自明</td><td>自己的私人设备</td></tr>
<tr><td>工资条、他人的人事资料（非本职工作）</td><td>可能违反公司保密规定</td><td>按公司规定</td></tr>
</table>''', ui=False)
