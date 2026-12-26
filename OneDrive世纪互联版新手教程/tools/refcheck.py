#!/usr/bin/env python3
# 核对文档里的"第 N 章 N.M 节""第 N 章问题 M"是否真的存在。用法：python3 tools/refcheck.py docs/附录D-按现象查问题.md（不带参数则查全部）
import re, sys, glob, os
D = os.path.join(os.path.dirname(__file__), '..', 'docs')
secs, probs = set(), set()
for f in glob.glob(os.path.join(D, '第*章-*.md')):
    n = int(os.path.basename(f)[1:3])
    for l in open(f, encoding='utf-8'):
        m = re.match(r'## (\d+)\.(\d+) ', l)
        if m: secs.add((int(m.group(1)), int(m.group(2))))
        m = re.match(r'### 问题 (\d+)', l)
        if m: probs.add((n, int(m.group(1))))
files = sys.argv[1:] or sorted(glob.glob(os.path.join(D, '*.md')))
bad = 0
for f in files:
    s = open(f, encoding='utf-8').read()
    for m in re.finditer(r'第 (\d+) 章 (\d+)\.(\d+) 节', s):
        a, b, c = map(int, m.groups())
        if a != b or (b, c) not in secs: print(os.path.basename(f), '找不到小节', m.group(0)); bad += 1
    for m in re.finditer(r'第 (\d+) 章(?:常见)?问题 (\d+)', s):
        a, b = map(int, m.groups())
        if (a, b) not in probs: print(os.path.basename(f), '找不到问题', m.group(0)); bad += 1
    # 同一章内的"问题 2"写成"第 N 章问题 1、问题 2"的第二个不检查
print('有问题的引用：', bad)
