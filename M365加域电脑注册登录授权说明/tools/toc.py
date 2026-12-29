#!/usr/bin/env python3
"""按 docs 里的实际标题重新生成 详细目录.md：python3 tools/toc.py"""
import os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
PARTS = [('第一部分　整体原理和过程', range(1, 5)), ('第二部分　每一步的原理和操作', range(5, 11)),
         ('第三部分　常见问题和解决办法', range(11, 23)), ('第四部分　补充操作', range(23, 24))]
files = sorted(f for f in os.listdir(DOCS) if f.endswith('.md'))
def section(fn):
    t = open(os.path.join(DOCS, fn), encoding='utf-8').read()
    h1 = t.split('\n', 1)[0][2:]
    out = [f'### [{h1}](docs/{fn})', '']
    for m in re.finditer(r'^## ((?:\d+|[A-F])\.\d+ .+)$', t, re.M):
        out.append('- ' + m.group(1))
    if '## ⚠ 常见问题' in t:
        s = t.split('## ⚠ 常见问题', 1)[1].split('\n## ', 1)[0]
        qs = re.findall(r'^### (.+)$', s, re.M)
        if qs:
            out.append('- ⚠ 常见问题：' + '；'.join(qs))
    if fn.startswith('附录') and not re.search(r'^## [A-F]\.\d', t, re.M):
        for m in re.finditer(r'^## (?!这个附录|参考资料)(.+)$', t, re.M):
            out.append('- ' + m.group(1))
    return out + ['']
lines = ['# 详细目录', '', '[← 返回 README](README.md)', '',
         '每章的小节标题和正文一致（由 `tools/toc.py` 按正文自动生成）。每章都有：这一章解决什么问题、开始之前、正文小节、⚠ 常见问题、📌 一句话总结、参考资料、下一章。第三部分每章讲一个问题，正文按「现象 → 原因 → 处理步骤 → 怎样算处理好 → 怎样预防」分小节。', '']
for name, rng in PARTS:
    lines += ['## ' + name, '']
    for n in rng:
        if n == 11:
            lines += section(next(f for f in files if f.startswith('第三部分导读-')))
        for fn in files:
            if fn.startswith(f'第{n:02d}章-'):
                lines += section(fn)
lines += ['## 附录', '']
for fn in files:
    if fn.startswith('附录'):
        lines += section(fn)
open(os.path.join(ROOT, '详细目录.md'), 'w', encoding='utf-8').write('\n'.join(lines))
print('详细目录 已生成')
