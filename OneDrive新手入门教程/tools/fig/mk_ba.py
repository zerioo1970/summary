#!/usr/bin/env python3
# 第五部分「做之前 / 做之后」对照图。用法：python3 mk_ba.py   （生成全部）
# 每张图：标题 + 表格（行：电脑上 / 云上 / 同事；列：做之前 / 做之后）+ 一句说明
import os
HERE = os.path.dirname(os.path.abspath(__file__))
HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'
CSS = '''<style>
.ba th.t{background:#e8f0fa}
.ba td.k{background:#f6f8fa;font-weight:600;width:150px}
.ba td{vertical-align:top}
.ba .chg{color:#b42318;font-weight:600}
.ba .same{color:#1a7f37;font-weight:600}
</style>'''
FIGS = {}
def fig(name, title, rows, note):
    trs = ''.join(f'<tr><td class="k">{k}</td><td>{a}</td><td>{b}</td></tr>' for k, a, b in rows)
    body = f'''{CSS}<div class="fig">
<div style="font-weight:700;font-size:17px;margin-bottom:8px">{title}</div>
<table class="grid ba" style="width:860px;background:#fff">
<tr><th></th><th class="t" style="width:330px">做之前</th><th class="t">做之后</th></tr>{trs}
</table><div class="note" style="width:860px;margin-top:10px">{note}</div></div></body></html>\n'''
    with open(os.path.join(HERE, 'src', name + '.html'), 'w', encoding='utf-8') as f:
        f.write(HEAD + body)

S = '<span class="same">不变</span>'
fig('ch16-01-暂停前后对照', '暂停同步：做之前 / 做之后',
    [('电脑上的文件', '都在，改了马上上传', f'都在，照常打开、修改 · {S}'),
     ('云上的文件', '和电脑上一样', '<span class="chg">停在暂停那一刻</span>，电脑上的新改动传不上去'),
     ('同事看到的', '你的最新改动', '<span class="chg">暂停前的内容</span>，看不到你新改的'),
     ('任务栏云朵', '蓝色云朵', '云朵上有暂停符号'),
     ('恢复以后', '—', '暂停期间的改动一次传上去，两边又一样了')],
    '暂停不删任何文件，只是先不上传、不下载。到时间自动恢复，也可以提前点「恢复同步」。')

fig('ch17-01-取消勾选前后对照', '取消勾选一个文件夹（例如「项目资料」）：做之前 / 做之后',
    [('这台电脑上', '「OneDrive - 示例科技」里有「项目资料」', '<span class="chg">「项目资料」不见了</span>，里面已下载的文件也从这台电脑上移走，空间腾出来'),
     ('云上（网页版）', '有「项目资料」', f'还有，一个文件都不少 · {S}'),
     ('你的其他电脑', '按各自的设置', f'{S}（每台电脑单独设置）'),
     ('同事打开共享链接', '能打开', f'照常能打开 · {S}'),
     ('想让它回来', '—', '重新勾选，文件夹回到这台电脑上')],
    '取消勾选只是「这台电脑先不放这个文件夹」，不是删除。')

fig('ch18-01-停止备份选留在电脑上', '停止备份桌面，选「仅保留在我的电脑上」：做之前 / 做之后',
    [('电脑桌面', '文件都在，位置是 …\\OneDrive - 示例科技\\桌面', '文件都在，位置变回 C:\\Users\\zhangsan\\Desktop，图标上<span class="chg">没有云朵和绿勾了</span>'),
     ('云上（网页版）', '「我的文件」里有「桌面」', '<span class="chg">「桌面」里的文件从云上删除</span>'),
     ('你的其他电脑', '也备份桌面的话，两台桌面一样', '<span class="chg">那台电脑桌面上的这些文件也会消失</span>'),
     ('以后新放到桌面的文件', '自动上传', '只在这台电脑上，电脑坏了就没了')],
    '适合：这些文件只在这台电脑上用，以后不想再上云。前提：先把桌面设为「始终保留在此设备上」，等全部下载完。')
fig('ch18-02-停止备份选留在OneDrive中', '停止备份桌面，选「仅保留在 OneDrive 中」：做之前 / 做之后',
    [('电脑桌面', '文件都在', '<span class="chg">变空了</span>（可能只留一个指向 OneDrive 的快捷方式）'),
     ('云上（网页版）', '「我的文件」里有「桌面」', f'还在，文件都在「OneDrive - 示例科技\\桌面」里 · {S}'),
     ('你的其他电脑', '也备份桌面的话，两台桌面一样', f'{S}'),
     ('以后新放到桌面的文件', '自动上传', '只在这台电脑上，不再上传')],
    '适合：这些文件这台电脑上用不到了，云上留着就行。拿不准时选这个，文件不会丢，需要的再从 OneDrive 文件夹复制回桌面。')

fig('ch19-01-停止同步团队库前后对照', '停止同步团队文件库「销售部 - 文档」：做之前 / 做之后',
    [('这台电脑上', 'C:\\Users\\zhangsan\\示例科技\\销售部 - 文档，文件带同步图标', '已下载的文件<span class="chg">留在电脑上，变成普通文件</span>，不再同步；只在云上的（蓝色云朵）从电脑上移走'),
     ('团队云上（SharePoint、Teams「文件」）', '全部文件', f'全部文件，一个不少 · {S}'),
     ('同事', '照常使用', f'照常使用，感觉不到变化 · {S}'),
     ('你还没传上去的改动', '—', '<span class="chg">只留在你电脑上，没有传到团队</span>'),
     ('以后同事的新改动', '自动同步到你电脑', '不再同步到你电脑，要看就去 Teams 或网页')],
    '停止同步只影响你这台电脑，团队的文件不受影响。千万不要直接删除电脑上的团队文件夹。')

fig('ch20-01-取消链接前后对照', '取消链接此电脑：做之前 / 做之后',
    [('这台电脑上已下载的文件（绿色勾）', '在，自动同步', '<span class="chg">还在，能打开，但不再同步</span>'),
     ('这台电脑上只在云上的文件（蓝色云朵）', '双击就下载', '<span class="chg">打不开或消失</span>，要去网页版打开'),
     ('云上（网页版）', '全部文件', f'全部文件，一个不少 · {S}'),
     ('你的其他电脑、同事', '照常', f'照常 · {S}'),
     ('任务栏云朵', '蓝色', '灰色（未登录）或消失'),
     ('同步的团队库', '在同步', '也一起停止同步')],
    '取消链接只是让这台电脑不再同步，不删云上的任何文件。之后在这台电脑上改的文件，不会传到云上。')
