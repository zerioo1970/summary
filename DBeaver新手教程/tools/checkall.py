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
actual=[p for p in imgs if '实机' in p.name]
if len(actual)<20: errors.append(f'实机截图少于 20 张：{len(actual)}')
for p in imgs:
 with p.open('rb') as f:
  sig=f.read(24)
  if sig[:8]!=b'\x89PNG\r\n\x1a\n': errors.append(f'不是 PNG: {p.name}'); continue
  w,h=struct.unpack('>II',sig[16:24])
  if (w,h)!=(1200,760): errors.append(f'图片尺寸 {p.name}: {w}x{h}')
for p in sorted(imgs-used): errors.append(f'正文未引用图片 {p.name}')
# 审查中发现的高风险约定也纳入自动检查。
init=(root/'code'/'sql'/'01-create-shop-demo.sql').read_text(encoding='utf-8')
reset=(root/'code'/'sql'/'00-reset-shop-demo.sql').read_text(encoding='utf-8')
readme=(root/'README.md').read_text(encoding='utf-8')
ch17=next((root/'docs').glob('第17章-*.md')).read_text(encoding='utf-8')
if 'TRIGGER, LOCK TABLES' in init: errors.append('shop_user 不应获得 TRIGGER 权限')
if 'FOREIGN_KEY_CHECKS = 0' in reset: errors.append('恢复脚本不应关闭 FOREIGN_KEY_CHECKS')
if 'orphan_count' not in reset: errors.append('恢复脚本缺少孤立数据验收')
for rel in ['ch14/procedures-in-dbeaver.sql','ch14/function-in-dbeaver-admin.sql','ch15/trigger-in-dbeaver-admin.sql']:
 text=(root/'code'/rel).read_text(encoding='utf-8')
 if 'DELIMITER' in '\n'.join(line for line in text.splitlines() if not line.lstrip().startswith('--')) or 'END$$' in text:
  errors.append(f'DBeaver 专用脚本含客户端分隔符：{rel}')
for name in ['get_product_count','get_products','get_category_stock','add_to_number','get_product_dashboard','adjust_stock','fn_price_level','trg_product_price_log']:
 if name not in readme: errors.append(f'README 对象清单缺少 {name}')
if 'routines_count = 7' not in ch17: errors.append('第 17 章例程验收数量不是 7')
if '管理员' not in ch17 or '1044' not in ch17: errors.append('第 17 章没有明确管理员还原和 1044 处理')

if errors:
 print('\n'.join('ERROR: '+x for x in errors)); raise SystemExit(1)
print(f'ALL OK: 19 章，{len(list((root/"docs").glob("附录*.md")))} 个附录，{len(imgs)} 张图片（{len(actual)} 张实机截图），内部链接和高风险约定全部有效')
