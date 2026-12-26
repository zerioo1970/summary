#!/usr/bin/env python3
# 第 26 章示意图：查看和管理共享
from mk import write
from share_ui import od_page, chip
from odpage import menu

ROWS = [('i-folder', '报价', ['12月20日', '张三', '<span class="ic i-st-share"></span> 已共享'], False),
        ('i-excel', '2026年客户名单.xlsx', ['12月22日', '张三', '<span class="ic i-st-share"></span> 已共享'], True),
        ('i-word', '产品介绍.docx', ['12月18日', '张三', '<span class="ic i-st-share"></span> 已共享'], False),
        ('i-pdf', '合同模板.pdf', ['12月10日', '张三', '专用'], False)]

# 01 打开管理访问权限
ov = menu(['打开', '预览', '共享', '复制链接', ('管理访问权限', 'on hl'), '-', '下载', '删除', '移动到', '复制到', '重命名', '-', '版本历史', '详细信息'],
          'left:560px;top:176px;width:200px')
write('ch26-01-打开管理访问权限', od_page(ROWS, overlay=ov, min_h=470),
      note='在文件上点右键（或点名字右边的「…」），选「管理访问权限」。也可以选中文件后点右上角的 ⓘ（详细信息），在「有访问权限」下面点「管理访问权限」。')

def person(av, name, mail, perm, cls='', tag=''):
    return f'''<div class="{cls}" style="display:flex;align-items:center;gap:10px;padding:8px 6px">
<span style="width:30px;height:30px;border-radius:50%;background:#c7e0f4;color:#0f548c;font-size:12px;display:inline-flex;align-items:center;justify-content:center;font-weight:700">{av}</span>
<div style="flex:1">{name} {tag}<div class="small">{mail}</div></div><span style="white-space:nowrap">{perm}</span></div>'''

EXT = '<span class="tag gray" style="font-size:11px;padding:0 6px">外部</span>'
def panel(tab='人员', body='', hl_stop='', width=440):
    tabs = ''.join(f'<span style="padding:6px 2px;{"border-bottom:2px solid #0f6cbd;font-weight:600" if t == tab else "color:#555"}">{t}</span>' for t in ['人员', '组', '链接'])
    return f'''<div class="dlg" style="width:{width}px;padding:18px 20px">
<div style="display:flex;align-items:center"><h4 style="flex:1;margin:0">管理访问权限</h4><span style="font-size:18px">×</span></div>
<div class="small" style="margin:4px 0 10px">2026年客户名单.xlsx</div>
<div style="display:flex;gap:22px;border-bottom:1px solid #e5e5e5;margin-bottom:6px">{tabs}</div>
{body}
<div style="border-top:1px solid #e5e5e5;margin-top:10px;padding-top:10px;display:flex;justify-content:space-between;align-items:center">
<span style="color:#0067b8">+ 授予访问权限</span><span class="btn {hl_stop}">停止共享</span></div></div>'''

PEOPLE = (person('张', '张三', 'zhangsan@sample.com.cn', '所有者') +
          person('李', '李四', 'lisi@sample.com.cn', '可以编辑 <span style="font-size:10px">▼</span>', cls='hl') +
          person('王', '王五', 'wangwu@sample.com.cn', '可以查看 <span style="font-size:10px">▼</span>') +
          person('刘', 'liu@kehu.example', 'liu@kehu.example', '可以查看 <span style="font-size:10px">▼</span>', tag=EXT, cls='hl-o'))
write('ch26-02-管理访问权限面板', panel('人员', PEOPLE, hl_stop='hl-b'),
      note='「人员」里列出所有能访问这个文件的人和权限。红框：同事李四可以编辑；橙框：外部客户，标着「外部」；蓝色虚线框：「停止共享」会收回所有人的权限。面板的样式随版本不同，以你看到的为准。')

# 03 修改权限
P2 = (person('张', '张三', 'zhangsan@sample.com.cn', '所有者') +
      person('李', '李四', 'lisi@sample.com.cn', '<span class="hl-b" style="padding:0 4px">可以编辑 <span style="font-size:10px">▼</span></span>') +
      person('王', '王五', 'wangwu@sample.com.cn', '可以查看 <span style="font-size:10px">▼</span>') +
      person('刘', 'liu@kehu.example', 'liu@kehu.example', '可以查看 <span style="font-size:10px">▼</span>', tag=EXT))
body = P2 + '''<div class="menu abs" style="left:220px;top:236px;width:200px">
<div class="mi">可以编辑</div><div class="mi on hl-o">可以查看</div><div class="sep"></div><div class="mi hl" style="color:#c50f1f">删除访问权限</div></div>'''
write('ch26-03-修改或删除某人的权限', '<div style="position:relative">' + panel('人员', body) + '</div>',
      note='点李四右边的「可以编辑 ▼」（蓝色虚线框）：选「可以查看」（橙框）就只能看不能改；选「删除访问权限」（红框）他就打不开了。菜单文字以实际为准。')

# 04 链接
def link(kind, desc, cls=''):
    return f'''<div class="{cls}" style="display:flex;align-items:center;gap:10px;padding:9px 6px;border-bottom:1px solid #f0f0f0">
<span class="ic i-lockf"></span><div style="flex:1"><b>{kind}</b><div class="small">{desc}</div></div><span>…</span></div>'''
LINKS = (link('示例科技 中拥有链接的人员', '可以编辑 · 由张三创建 · 12月22日') +
         link('任何人', '可以查看 · 2027年1月31日到期', cls='hl') +
         link('特定人员', 'liu@kehu.example · 可以查看'))
body = LINKS + '''<div class="menu abs" style="left:230px;top:212px;width:180px"><div class="mi">复制链接</div><div class="mi">链接设置</div><div class="mi hl-o" style="color:#c50f1f">删除链接</div></div>'''
write('ch26-04-查看和删除链接', '<div style="position:relative">' + panel('链接', body) + '</div>',
      note='切到「链接」，列出这个文件建过的所有共享链接。点某个链接右边的「…」→「删除链接」，拿到这个链接的人就打不开了。红框的「任何人」链接最需要检查。')

# 05 停止共享确认
write('ch26-05-停止共享确认', '''<div class="dlg" style="width:460px">
<h4>停止共享?</h4>
<div>将删除所有共享链接，并删除除你以外所有人对“2026年客户名单.xlsx”的访问权限。</div>
<div class="btns"><span class="btn d hl">停止共享</span><span class="btn">取消</span></div></div>''',
      note='点「停止共享」后出现确认。确认后，只剩你自己能访问。提示文字以实际为准。')

# 06 文件夹继承
write('ch26-06-文件夹权限继承', '''<div style="width:820px">
<div class="card orange"><h5><span class="ic i-folder-share"></span> 文件夹「报价」共享给了李四（可以编辑）</h5>
<div style="margin-left:26px;line-height:2.1">
<div><span class="ic i-excel"></span> 报价单.xlsx　<span class="small">→ 李四能看、能改</span></div>
<div><span class="ic i-excel"></span> 报价单-华东.xlsx　<span class="small">→ 李四能看、能改</span></div>
<div class="hl" style="display:inline-block;padding:0 6px"><span class="ic i-excel"></span> 内部成本表.xlsx（今天新放进来的）　<span class="small" style="color:#c50f1f">→ 李四也能看、能改</span></div>
<div><span class="ic i-folder"></span> 华东客户（子文件夹）　<span class="small">→ 里面的文件李四也能访问</span></div>
</div></div>
<div class="note" style="margin-top:10px">文件夹共享以后，里面现有的和<b>以后放进去的</b>文件、子文件夹，都自动共享给同样的人。这叫"继承权限"。</div></div>''', ui=False)

# 07 共享视图
rows = [('i-excel', '2026年客户名单.xlsx', ['12月22日', '李四、王五 等 3 人', '链接：任何人 <span class="tag" style="font-size:11px;padding:0 6px">注意</span>'], False),
        ('i-folder', '报价', ['12月20日', '李四', '可以编辑'], False),
        ('i-word', '产品介绍.docx', ['12月18日', 'liu@kehu.example ' + EXT, '可以查看'], False)]
cmd = '<span style="color:#555">与我共享</span><span class="hl" style="padding:2px 8px;border-bottom:2px solid #0f6cbd;font-weight:600">我共享的</span>'
write('ch26-07-我共享的', od_page(rows, crumb='共享', left_on='共享', cmd=cmd, cols=('名称', '共享时间', '共享给', '方式')),
      note='左侧点「共享」，切到「我共享的」（新版可能叫「由你共享」），一次看到你共享出去的所有文件。列名和显示方式以实际为准。')

# 08 停止共享后对方还能看到
write('ch26-08-停止共享收不回的副本', '''<div class="row-flex" style="width:840px">
<div class="card green" style="flex:1"><h5><span class="ic i-check"></span> 停止共享能收回的</h5>
<div class="small" style="line-height:1.9">· 在线打开你的文件<br>· 用共享链接再次打开<br>· 通过「与我共享」「添加到我的文件」看到的文件<br>· 对方电脑上<b>同步的快捷方式</b>里的文件（下次同步时消失）</div></div>
<div class="card red" style="flex:1"><h5><span class="ic i-x"></span> 停止共享收不回的</h5>
<div class="small" style="line-height:1.9">· 对方已经<b>下载</b>到电脑上的副本<br>· 对方另存、复制到别处的文件<br>· 截图、打印出来的纸<br>· 转发出去的附件</div></div>
</div><div class="note" style="width:840px;margin-top:10px">所以：共享前想清楚（第 37 章）；不想让对方留存的文件，共享时选「阻止下载」（第 24 章）。</div>''', ui=False)
