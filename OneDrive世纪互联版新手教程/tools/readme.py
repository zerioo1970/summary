#!/usr/bin/env python3
# OneDrive世纪互联版新手教程/tools/readme.py
# 按 详细目录.md 和 docs/ 里已有的章节文件，重写 README 的「进度」和「目录」两节。
import re, os, glob
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
d = open(os.path.join(ROOT, '详细目录.md'), encoding='utf-8').read()
r = open(os.path.join(ROOT, 'README.md'), encoding='utf-8').read()

def doc(num):
    f = glob.glob(os.path.join(ROOT, 'docs', f'{num}-*.md'))
    return os.path.basename(f[0]) if f else None

prog = ['| 部分 | 章节 | 状态 |', '|---|---|---|']
toc = []
for blk in re.split(r'(?m)^## ', d)[1:]:
    title = blk.splitlines()[0].strip()
    chs = re.findall(r'^### (第\d\d章|附录.)　(.+)$', blk, re.M)
    if not chs: continue
    toc.append('### ' + title)
    done = 0
    for num, name in chs:
        mark = ''
        if '⭐' in name:
            name, mark = name.split(' ⭐', 1)
            mark = ' ⭐' + mark
        f = doc(num)
        if f:
            done += 1
            toc.append(f'- [{num}　{name}](docs/{f}) ✅{mark}')
        else:
            toc.append(f'- {num}　{name}{mark}')
    toc.append('')
    if title.startswith('附录'):
        rng = f'附录 {chs[0][0][-1]}–{chs[-1][0][-1]}'; label = '附录'
    else:
        nums = [int(n[1:3]) for n, _ in chs]
        rng = f'第 {nums[0]:02d}–{nums[-1]:02d} 章'
        label = re.sub(r'^第(.)部分　', r'\1　', title)
    st = '✅ 已完成' if done == len(chs) else ('⏳ 未开始' if done == 0 else f'✍ 进行中（{done}/{len(chs)}）')
    prog.append(f'| {label} | {rng} | {st} |')

a = r.index('## 进度'); b = r.index('## 目录')
r = r[:a] + '## 进度\n\n' + '\n'.join(prog) + '\n\n' + '## 目录\n\n' + '\n'.join(toc).rstrip() + '\n'
open(os.path.join(ROOT, 'README.md'), 'w', encoding='utf-8').write(r)
print('README 已更新')
