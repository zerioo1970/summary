"""生成第 2 章的时间线图 ch02-02（数据来自 Ubuntu 26.04 的 /usr/share/distro-info/ubuntu.csv）"""
from datetime import date
S, E = date(2024, 1, 1), date(2030, 1, 1)
def pos(d): return (d - S).days / (E - S).days * 100
rows = [
 ('24.04 LTS', 'b-lts', date(2024,4,25), date(2029,5,31), '24.04 LTS：标准支持到 2029-05'),
 ('24.10', 'b-int', date(2024,10,10), date(2025,7,10), '9 个月'),
 ('25.04', 'b-int', date(2025,4,17), date(2026,1,15), '9 个月'),
 ('25.10', 'b-int', date(2025,10,9), date(2026,7,9), '9 个月'),
 ('26.04 LTS', 'b-lts', date(2026,4,23), date(2031,5,29), '26.04 LTS：标准支持到 2031-05（本书）'),
 ('26.10', 'b-int', date(2026,10,15), date(2027,7,15), '9 个月'),
 ('27.04 开发中', 'b-int', date(2027,4,22), date(2028,1,20), '9 个月'),
 ('28.04 LTS', 'b-dev', date(2028,4,20), date(2033,5,31), '预计 2028 年 4 月发布'),
]
h = ['<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body><div class="fig">',
     '<div class="title">Ubuntu 每半年发布一个版本，每两年的 4 月发布一个 LTS</div>',
     '<div class="sub">横条表示标准支持期（能收到安全更新的时间）；LTS 的横条超出右边界，表示一直延续到图外</div>',
     '<div class="tl"><div class="axis">' + ''.join(f'<div>{y}</div>' for y in range(2024, 2030)) + '</div>']
for lab, cls, a, b, txt in rows:
    l = pos(a); w = min(pos(b), 100) - l
    h.append(f'<div class="row"><div class="lab">{lab}</div><div class="track"><div class="bar {cls}" style="left:{l:.2f}%;width:{w:.2f}%">{txt}</div></div></div>')
h.append('</div><div class="legend"><span><i class="b-lts"></i>LTS 长期支持版：5 年</span><span><i class="b-int"></i>普通版（interim）：9 个月</span><span><i class="b-dev"></i>还没发布</span></div>')
h.append('<div class="note">数据来源：Ubuntu 26.04 自带的 /usr/share/distro-info/ubuntu.csv（2.6 节第 3 步亲手查看）。28.04 的日期是按惯例推算的。</div></div></body></html>')
open('src/ch02-02-发布节奏时间线.html', 'w', encoding='utf-8').write('\n'.join(h))
