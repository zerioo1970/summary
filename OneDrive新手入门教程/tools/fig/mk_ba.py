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
