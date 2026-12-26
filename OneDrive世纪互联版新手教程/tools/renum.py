#!/usr/bin/env python3
# 按出现顺序重新编号一章里的图注（*图 N-M ...*），并同步正文里的"图 N-M"引用。
# 用法：python3 tools/renum.py 21
import re, sys, glob, os
n = sys.argv[1].zfill(2); c = str(int(n))
p = glob.glob(os.path.join(os.path.dirname(__file__), '..', 'docs', f'第{n}章-*.md'))[0]
s = open(p, encoding='utf-8').read()
caps = re.findall(rf'^\*图 {c}-(\d+)', s, re.M)
mp = {old: str(i + 1) for i, old in enumerate(caps)}
if len(set(caps)) != len(caps): print('有重复的图号：', caps)
s2 = re.sub(rf'图 {c}-(\d+)', lambda m: f'图 {c}-{mp.get(m.group(1), m.group(1))}', s)
open(p, 'w', encoding='utf-8').write(s2)
print('原顺序', caps, '→ 1..', len(caps))
