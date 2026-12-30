#!/usr/bin/env python3
"""全书检查：章节小节引用、相对链接、图片"""
import re, os, glob
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
docs = sorted(glob.glob(f'{R}/docs/*.md'))
heads = {}
for d in docs:
    m = re.match(r'第(\d+)章', os.path.basename(d))
    if m:
        s = open(d, encoding='utf-8').read()
        heads[int(m.group(1))] = set(re.findall(r'^#{2,4} (\d+\.\d+(?:\.\d+)?)', s, re.M))
bad = 0
for d in docs + [f'{R}/README.md']:
    s = open(d, encoding='utf-8').read()
    name = os.path.relpath(d, R)
    cur = re.match(r'第(\d+)章', os.path.basename(d))
    for ch, sec in re.findall(r'第 (\d+) 章 (\d+\.\d+(?:\.\d+)?) 节', s):
        if sec not in heads.get(int(ch), set()) or not sec.startswith(ch + '.'):
            print('引用不存在', name, f'第 {ch} 章 {sec} 节'); bad += 1
    if cur:
        for sec in re.findall(r'(?<![\d.第 ])(\d+\.\d+) 节', s):
            if sec.startswith(cur.group(1).lstrip('0') + '.') and sec not in heads[int(cur.group(1))]:
                print('本章小节不存在', name, sec); bad += 1
    base = os.path.dirname(d)
    for link in re.findall(r'\]\(([^)#]+?)(?:#[^)]*)?\)', s):
        if link.startswith('http'): continue
        if not os.path.exists(os.path.join(base, link)):
            print('链接不存在', name, link); bad += 1
print('检查完成，问题数', bad)
