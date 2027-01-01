#!/usr/bin/env python3
"""检查全书章节、内部链接、图片尺寸和未完成标记。"""
from pathlib import Path
import re,subprocess,sys,struct
root=Path(__file__).resolve().parents[1]
for n in range(1,20):
 subprocess.run([sys.executable,str(root/'tools'/'check.py'),str(n)],check=True)
errors=[]; used=set()
for md in [root/'README.md',root/'详细目录.md',*sorted((root/'docs').glob('*.md'))]:
 s=md.read_text(encoding='utf-8')
 for link in re.findall(r'!?\[[^]]*\]\(([^)#]+)(?:#[^)]+)?\)',s):
  if re.match(r'https?://',link): continue
  p=(md.parent/link).resolve()
  if not p.exists(): errors.append(f'{md.name}: 链接不存在 {link}')
  if '/images/' in str(p): used.add(p)
 for mark in ['待核实','📝 下一章','TODO']:
  if mark in s: errors.append(f'{md.name}: 残留 {mark}')
imgs=set((root/'docs'/'images').glob('*.png'))
for p in imgs:
 with p.open('rb') as f:
  sig=f.read(24)
  if sig[:8]!=b'\x89PNG\r\n\x1a\n': errors.append(f'不是 PNG: {p.name}'); continue
  w,h=struct.unpack('>II',sig[16:24])
  if (w,h)!=(1200,760): errors.append(f'图片尺寸 {p.name}: {w}x{h}')
for p in sorted(imgs-used): errors.append(f'正文未引用图片 {p.name}')
if errors:
 print('\n'.join('ERROR: '+x for x in errors)); raise SystemExit(1)
print(f'ALL OK: 19 章，{len(list((root/"docs").glob("附录*.md")))} 个附录，{len(imgs)} 张图片，内部链接全部有效')
