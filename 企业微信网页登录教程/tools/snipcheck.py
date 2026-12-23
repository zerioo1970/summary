#!/usr/bin/env python3
"""检查正文里以 // 🟨 或 <!-- 🟨 开头的代码片段，必须逐字出现在 code/ 下的某个文件里"""
import re, sys, os, glob
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
files = {p: open(p, encoding='utf-8').read() for p in glob.glob(f'{R}/code/**/*.*', recursive=True) if not p.endswith(('.dll', '.png'))}
for name in sys.argv[1:]:
    s = open(f'{R}/docs/{name}.md', encoding='utf-8').read()
    for b in re.findall(r'```\w*\n(.*?)```', s, re.S):
        if b.lstrip().startswith(('// 🟨', '<!-- 🟨', '    ["zhaoliu"]')):
            ok = any(b in t for t in files.values())
            print(name, '片段', 'OK' if ok else 'MISMATCH', b.splitlines()[0][:60])
