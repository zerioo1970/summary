#!/usr/bin/env python3
"""从完整版的两张图生成简化版用的图（章节引用换成简化版编号）：
python3 简化版/tools/mkfig.py，然后 bash 简化版/tools/shot.sh"""
import os
H = os.path.dirname(os.path.abspath(__file__))
FULL = os.path.join(H, '..', '..', 'tools', 'fig', 'src')
OUT = os.path.join(H, 'fig', 'src')
def conv(src, dst, pairs):
    t = open(os.path.join(FULL, src), encoding='utf-8').read()
    for a, b in pairs:
        assert a in t, (src, a)
        t = t.replace(a, b)
    open(os.path.join(OUT, dst), 'w', encoding='utf-8').write(t)
conv('ch02-01-从域账号登录到装好Office.html', 's3-01-安装和自动激活的条件.html', [
    ('<span>第 4 章</span>', '<span>故障定位「网络」</span>'),
    ('第 5 章、第 9 章 9.4 节、第 15 章', '故障 5'),
    ('附录 F），或按第 9 章 9.3 节第 ④ 项逐项看', '3.2 节），或按 3.1 节的表逐项看'),
    ('<span>第 9 章 9.3 节</span>', '<span>3.1 节的表</span>'),
    ('<span>第 22 章</span>', '<span>故障 12</span>'),
    ('第 6、14 章；双重状态见第 11 章', '故障 4；双重状态见故障 1'),
    ('第 7、13 章', '故障 3'),
    ('第 10 章、第 23 章 23.2 节', '3.3 节「Intune 推送」'),
    ('第 9 章 9.4 节；没有这个按钮见第 16 章）', '3.3 节；没有这个按钮见故障 6）'),
    ('确认装好了没有见第 23 章 23.3 节', '确认装好了没有见 3.3 节'),
    ('激活不了（第 22 章）', '激活不了（故障 12）'),
    ('（第 20 章）', '（故障 10）'),
])
t = open(os.path.join(FULL, 'ch02-02-完整流程总图.html'), encoding='utf-8').read()
pairs = [('第 5 章　2.1 节第 2 项', '3.1 节第 2 项'), ('第 6 章　2.1 节第 5 项', '3.1 节第 5 项'),
         ('第 7 章　2.1 节第 4、6 项', '3.1 节第 4、6 项'), ('第 8 章　2.1 节第 6 项', '3.1 节第 6 项'),
         ('第 9 章　2.1 节第 2 项', '3.1 节第 2 项'), ('第 10 章　2.1 节第 7 项', '3.1 节第 7 项'),
         ('（第 20 章）', '（故障 10）'),
         ('环节和第 2 章各节一致，每个环节右侧标了详见哪一章，以及对应 2.1 节那张条件图的第几项。',
          '每个环节右侧标了它对应第 3 章 3.1 节条件图的第几项；某一步出问题时会看到什么现象，见故障定位表。')]
for a, b in pairs:
    assert a in t, a
    t = t.replace(a, b)
open(os.path.join(OUT, 's1-01-完整流程图.html'), 'w', encoding='utf-8').write(t)
print('ok')
