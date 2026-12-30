#!/usr/bin/env python3
"""按 docs/ 里已有的文件，更新 README 目录链接和进度表：python3 tools/readme.py"""
import os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
p = os.path.join(ROOT, 'README.md')
t = open(p, encoding='utf-8').read()
docs = set(os.listdir(os.path.join(ROOT, 'docs')))

def fname(key, title):
    return key + '-' + re.sub(r'[\s/\\:*?"<>|#]', '', title) + '.md'

def link(m):
    key, title, rest = m.group(1), m.group(2).strip(), m.group(3) or ''
    f = fname(key, title)
    if f in docs:
        return f'- [{key}　{title}](docs/{f}){rest}'
    return f'- {key}　{title}{rest}'
t = re.sub(r'^- \[?(第\d\d章|附录[A-F]|第三部分导读)　([^\]\n：]+)(?:\]\([^)]*\))?(：[^\n]*)?$', link, t, flags=re.M)

def done(keys):
    have = [k for k in keys if any(d.startswith(k + '-') for d in docs)]
    return '✅ 已完成' if len(have) == len(keys) else ('📝 进行中' if have else '📝 待写')
rows = {
    '一　整体原理和过程': [f'第{i:02d}章' for i in range(1, 5)],
    '二　每一步的原理和操作': [f'第{i:02d}章' for i in range(5, 11)],
    '三　常见问题和解决办法': [f'第{i:02d}章' for i in range(11, 23)],
    '四　补充操作': ['第23章'],
    '附录': ['附录' + c for c in 'ABCDEF'],
}
for name, keys in rows.items():
    t = re.sub(r'^(\| ' + re.escape(name) + r' \| [^|]+ \| )[^|]+( \|)$', lambda m: m.group(1) + done(keys) + m.group(2), t, flags=re.M)
open(p, 'w', encoding='utf-8').write(t)
print('README 已更新')
