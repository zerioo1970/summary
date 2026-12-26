from odpage import *

ALL = ['报价', '周报', '项目资料', '客户名单', '产品介绍', '合同模板']
CMD = '<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>'
SELCMD = '<span>共享</span><span>复制链接</span><span>下载</span><span>删除</span><span>移动到</span><span>复制到</span><span>…</span><span style="margin-left:auto" class="tag b">已选择 {n} 个</span>'

# 01 选中文件
write('ch06-01-选中文件', od(
    '<span class="hl-o" style="display:flex;gap:18px;padding:2px 6px"><span>共享</span><span>复制链接</span><span>下载</span><span>删除</span><span>移动到</span><span>复制到</span><span>…</span></span><span style="margin-left:auto" class="tag b">已选择 2 个</span>',
    '我的文件',
    head(check=True) + rows(ALL, sel=('客户名单', '产品介绍'), check=True).replace(
        '<td style="width:26px;padding-right:0"><span style="display:inline-flex', '<td style="width:26px;padding-right:0" class="hl"><span style="display:inline-flex'),
    body_h=380),
    note='红框：每行最左边的小圆圈，点一下打勾表示选中。橙框：选中后命令栏换成对文件的操作。右上角显示选中了几个。')

# 02 右键菜单
write('ch06-02-右键菜单', od(CMD, '报价',
    head() + rows(['报价单', ('i-excel', '报价单-华东区.xlsx', '12月21日', '张三', '42 KB', '专用')], sel=('报价单',)),
    overlay=menu(['打开', '预览', '共享', '复制链接', '管理访问权限', ('☆ 添加到收藏夹', ''), '下载', '删除',
                  ('重命名', 'on hl'), '移动到', '复制到', '版本历史记录', '详细信息'],
                 'left:200px;top:110px;width:200px'), body_h=560),
    note='在文件上点右键，或点文件名右边的「…」，都会出现这个菜单。红框是「重命名」。菜单项和顺序以实际为准。')

# 03 重命名
write('ch06-03-重命名', od(CMD, '报价', head() + rows(['报价单']),
    overlay='''<div class="dlg abs" style="left:90px;top:50px;width:420px">
<h4>重命名</h4>
<div class="hl" style="border:1px solid #888;border-radius:4px;padding:5px 10px"><span style="background:#cce4f7">报价单-华东区</span>.xlsx</div>
<div class="btns"><span class="btn">取消</span><span class="btn p hl-o">重命名</span></div></div>''', body_h=260),
    note='只改点号前面的部分，「.xlsx」这类扩展名不要动。有的界面只显示点号前面的部分，扩展名会自动保留。')

# 04 移动到 面板
def move_panel(title, left_items, crumb, folders, btn='移动到此处'):
    li = ''.join(f'<div style="padding:6px 10px;{"background:#e1effa;font-weight:600;" if on else ""}">{t}</div>' for t, on in left_items)
    fl = ''.join(f'<div style="padding:7px 10px;border-bottom:1px solid #f3f2f1;display:flex;gap:8px;align-items:center"><span class="ic {ic}"></span>{n}</div>' for ic, n in folders)
    return f'''<div class="abs" style="right:0;top:0;bottom:0;width:470px;background:#fff;border-left:1px solid #c8c6c4;box-shadow:-6px 0 16px rgba(0,0,0,.12);display:flex;flex-direction:column">
<div style="padding:14px 16px;font-size:16px;font-weight:600;display:flex;justify-content:space-between">{title}<span class="muted">×</span></div>
<div style="display:flex;flex:1">
 <div style="width:150px;border-right:1px solid #edebe9;font-size:13px">{li}</div>
 <div style="flex:1"><div style="padding:6px 10px;color:#605e5c">{crumb}</div>{fl}</div>
</div>
<div style="padding:12px 16px;border-top:1px solid #edebe9;display:flex;justify-content:flex-end;gap:8px"><span class="btn">取消</span><span class="btn p hl">{btn}</span></div></div>'''

write('ch06-04-移动到面板', od(SELCMD.format(n=1), '我的文件',
    head(check=True) + rows(ALL, sel=('客户名单',), check=True),
    overlay=move_panel('将 1 个项目移动到', [('我的文件', True), ('<span class="small">快速访问</span>', False),
        ('<span class="ic i-sp"></span> 销售部', False), ('<span style="color:#0f6cbd">更多位置…</span>', False)],
        '我的文件', [('i-folder', '报价'), ('i-folder', '周报'), ('i-folder', '项目资料')]), body_h=400),
    note='左栏选「我的文件」还是团队站点；右栏双击进入要放的文件夹，再点红框里的按钮。复制时按钮叫「复制到此处」之类，用法一样。')

write('ch06-05-移到销售部文档库', od(SELCMD.format(n=1), '我的文件',
    head(check=True) + rows(ALL, sel=('客户名单',), check=True),
    overlay=move_panel('将 1 个项目移动到', [('我的文件', False), ('<span class="small">快速访问</span>', False),
        ('<span class="ic i-sp"></span> 销售部', True), ('<span style="color:#0f6cbd">更多位置…</span>', False)],
        '销售部 › 文档 › <b>客户资料</b>', [('i-folder', '2025年'), ('i-folder', '2026年')]), body_h=400),
    note='左栏点「销售部」，右栏依次进入「文档」→「客户资料」。看不到团队站点时点「更多位置…」。移到团队库后，文件归团队所有，团队成员都能看到。')

# 06 删除确认
write('ch06-06-删除确认', od(SELCMD.format(n=2).replace('<span>删除</span>', '<span class="hl">删除</span>'), '我的文件',
    head(check=True) + rows(ALL, sel=('周报', '产品介绍'), check=True),
    overlay='''<div class="dlg abs" style="left:120px;top:70px;width:420px">
<h4>删除?</h4>
<div>是否确实要将这 2 个项目发送到回收站?</div>
<div class="btns"><span class="btn p hl-o">删除</span><span class="btn">取消</span></div></div>''', body_h=380),
    note='删除前看清右上角选中了几个、是哪几个。删掉的文件进入回收站（第 9 章），电脑上同步的那一份也会跟着消失。')

# 07 收藏夹
write('ch06-07-收藏夹', od('<span>排序</span><span>视图</span>', '收藏夹',
    '<tr><th>名称</th><th>位置</th><th>修改时间</th><th></th></tr>' + ''.join(
        f'<tr><td><div class="namecell"><span class="ic {ic}"></span>{n}</div></td><td>{loc}</td><td>{t}</td><td style="width:60px"><span style="color:#f2a900;font-size:16px;padding:0 4px" class="{c}">★</span></td></tr>'
        for ic, n, loc, t, c in [('i-excel', '2026年客户名单.xlsx', '我的文件', '12月22日', 'hl'),
                                 ('i-folder', '报价', '我的文件', '12月20日', ''),
                                 ('i-word', '销售制度.docx', '销售部 › 文档', '12月05日', '')]),
    active='收藏夹', tab='收藏夹 - OneDrive', body_h=320),
    note='左侧点「收藏夹」，列出所有加了星标的文件和文件夹，包括团队站点里的。红框里的实心星表示已收藏，点一下取消。')
