# 第07章（新手版）配图：原理图，章号按本书
import os
SRC = os.path.join(os.path.dirname(__file__), 'src')

HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'
TAIL = '</div></body></html>\n'
STYLE = '''<style>
.fig{width:min-content}
.ok{color:#107c10;font-weight:600}.warn{color:#c50f1f;font-weight:600}.mid{color:#8a5a00;font-weight:600}
.cards{display:grid;grid-template-columns:repeat(2,420px);gap:14px}
.cards .card h4{margin:0 0 8px;font-size:16px}
.cards .card div{font-size:13px;line-height:1.8}
.cards .card.g{border-color:#5cb85c;background:#f0faf0}
.cards .card.r{border-color:#e06666;background:#fff0f0}
</style>'''

def write(name, cls, body):
    open(os.path.join(SRC, name + '.html'), 'w', encoding='utf-8').write(
        HEAD + f'<div class="{cls}">\n' + STYLE + body + TAIL)

# 01 释放空间和删除
rows = [
    ('电脑上', '只剩名字（蓝色云朵），几乎不占 C 盘', '文件消失'),
    ('云上', '<b>完整保留</b>', '<span class="warn">也被删除</span>，进网页版回收站'),
    ('其他电脑上', '不受影响', '<span class="warn">也消失</span>'),
    ('共享的同事', '照常能打开', '<span class="warn">打不开了</span>'),
    ('云上已用空间', '<b>不变</b>（只腾 C 盘）', '暂时不变，回收站清空后才减少'),
    ('想再用', '联网时双击，自动下载', '要去网页版回收站还原（第 13 章）'),
    ('适合', 'C 盘满了，文件还要留着', '文件确实不要了'),
]
t = ('<table class="grid" style="width:860px;background:#fff">'
     '<tr><th style="width:130px"></th><th style="background:#eef6ff"><span class="ic i-st-cloud"></span> 释放空间</th>'
     '<th style="background:#fff0f0"><span class="ic i-trash"></span> 删除（Delete 键）</th></tr>')
for a, b, c in rows:
    t += f'<tr><td><b>{a}</b></td><td>{b}</td><td>{c}</td></tr>'
t += '</table>'
write('nb07-01-释放空间和删除', 'fig', t)

# 02 C 盘还是满：排查表
rows = [
    ('OneDrive 其实占得不多', '「OneDrive - 示例科技」属性里「占用空间」只有几 GB', '看「下载」文件夹、临时文件、电脑回收站；还不行找 IT'),
    ('文件夹被设成「始终保留在此设备上」', '文件夹是<b>绿色实心勾</b>', '右键 → 释放空间'),
    ('打开过的文件都留在电脑上', '很多<b>绿色空心勾</b>', '释放空间；打开存储感知（7.6 节）'),
    ('点过「下载所有文件」', '几乎全是绿色实心勾', '改回「释放磁盘空间」（7.7 节）'),
    ('同步了很大的团队库', '公司名「示例科技」的「占用空间」很大', '在每个库上释放空间（7.4 节）'),
    ('个人版也占了 C 盘', '「OneDrive - Personal」的「占用空间」很大', '同样右键 → 释放空间'),
    ('C 盘本身太小', '全部释放后还是不够', '找 IT（第 15 章）'),
]
t = ('<table class="grid" style="width:900px;background:#fff">'
     '<tr><th style="width:250px">可能的原因</th><th>怎么看出来</th><th style="width:290px">处理</th></tr>')
for a, b, c in rows:
    t += f'<tr><td>{a}</td><td>{b}</td><td>{c}</td></tr>'
t += '</table>'
write('nb07-02-C盘还是满的排查', 'fig', t)

# 03 几种清理会不会碰 OneDrive 文件
cards = [
    ('g', '<span class="ic i-st-cloud"></span> 右键「释放空间」', ['只删电脑上的那一份', '云上完整保留', '<span class="ok">清 OneDrive 文件就用它</span>']),
    ('g', '存储感知：本地可用的云内容', ['把很久没打开的文件变回蓝色云朵', '不删除文件，云上不受影响', '<span class="ok">可以放心打开</span>']),
    ('g', 'Windows 自带「磁盘清理」', ['清临时文件、系统更新残留等', '不碰 OneDrive 里的文件', '<span class="mid">不认识的项目不要勾</span>']),
    ('r', '第三方清理、加速软件', ['可能把 OneDrive 文件当垃圾删掉', '删除会同步到云上，同事也没了', '<span class="warn">不要用它清 OneDrive 文件夹</span>']),
]
t = '<div class="cards">'
for c, h, items in cards:
    t += f'<div class="card {c}"><h4>{h}</h4>' + ''.join(f'<div>· {i}</div>' for i in items) + '</div>'
t += '</div>'
write('nb07-03-几种清理会不会删OneDrive文件', 'fig', t)
