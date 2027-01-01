#!/usr/bin/env python3
"""检查指定章节的结构、图片链接、图号和常见问题五要素。"""
from pathlib import Path
import re,sys
n=int(sys.argv[1]); root=Path(__file__).resolve().parents[1]
files=list((root/'docs').glob(f'第{n:02d}章-*.md'))
if len(files)!=1: raise SystemExit(f'应有且只有一个第 {n:02d} 章文件，实际 {len(files)} 个')
p=files[0]; s=p.read_text(encoding='utf-8'); errors=[]
required=['## 这一章学什么','## 开始之前','## ⚠ 常见问题','## 📌 一句话总结','## 下一章']
for x in required:
 if x not in s: errors.append('缺少 '+x)
imgs=re.findall(r'!\[[^]]*\]\(([^)]+)\)',s)
if len(imgs)<4: errors.append(f'图片少于 4 张：{len(imgs)}')
for x in imgs:
 if not (p.parent/x).exists(): errors.append('图片不存在 '+x)
labels=re.findall(r'\*图\s*'+str(n)+r'-(\d+)([A-Z]?)',s)
primary=[int(num) for num,suffix in labels if not suffix]
if primary!=list(range(1,len(primary)+1)): errors.append(f'主图号不连续：{primary}')
if len(labels)!=len(set(labels)): errors.append(f'图号重复：{labels}')
probs=s.split('## ⚠ 常见问题',1)[1].split('## 📌 一句话总结',1)[0] if '## ⚠ 常见问题' in s and '## 📌 一句话总结' in s else ''
for block in re.split(r'(?=### 问题)',probs)[1:]:
 title=block.splitlines()[0]
 for x in ['**现象**','**原因**','**处理步骤**','**怎样算处理好**','**怎样预防**']:
  if x not in block: errors.append(f'{title} 缺少 {x}')
if errors:
 print('\n'.join('ERROR: '+x for x in errors)); raise SystemExit(1)
print(f'OK {p.name}: {len(s.splitlines())} 行，{len(imgs)} 张图，{len(re.findall(r"### 问题",probs))} 个常见问题')
