"""检查一章的骨架顺序、图片、图注、常见问题五要素和参考答案隔离。用法：python3 tools/check.py 01"""
import re, sys, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
nn = sys.argv[1]
f = next((root / 'docs').glob(f'第{nn}章-*.md'))
t = f.read_text(encoding='utf-8')
errs = []
need = ['## 这一章学什么', '## 开始之前', '## ⚠ 常见问题', '## 🎯 动手练习', '## 📌 一句话总结',
        '## 和 SQL Server 不同的地方', '## 下一章', '## 参考答案']
pos = [t.find(h) for h in need]
for h, p in zip(need, pos):
    if p < 0: errs.append('缺少小节 ' + h)
if all(p >= 0 for p in pos) and pos != sorted(pos): errs.append('小节顺序不对')
imgs = re.findall(r'!\[[^\]]*\]\(([^)]+)\)', t)
for bad in re.findall(r'!\[[^\]\n]*\[', t): errs.append('图片说明文字里不能有方括号：' + bad[:40])
for img in imgs:
    if not (f.parent / img).exists(): errs.append('图片不存在 ' + img)
# 图号连续、每张图下面有图注
nums = [int(m) for m in re.findall(rf'\*图 {int(nn)}-(\d+)', t)]
if nums != list(range(1, len(nums) + 1)): errs.append(f'图号不连续 {nums}')
if len(nums) != len(imgs): errs.append(f'图片 {len(imgs)} 张，图注 {len(nums)} 个')
for i, img in enumerate(imgs, 1):
    n = re.match(r'images/ch\d\d-(\d\d)-', img)
    if n and int(n.group(1)) != i: errs.append(f'第 {i} 张图的文件序号是 {n.group(1)}，运行 python3 tools/renum.py {nn}')
for blk in re.split(r'\n### ', t.split('## ⚠ 常见问题')[1].split('## 🎯')[0])[1:]:
    for k in ['**现象**', '**原因**', '**处理步骤**', '**怎样算处理好**', '**怎样预防**']:
        if k not in blk: errs.append('常见问题「' + blk.splitlines()[0] + '」缺 ' + k)
if not re.search(r'\n((?:\n){30,})## 参考答案', t): errs.append('参考答案前空行不足 30 行')
if '```mermaid' in t: errs.append('正文里不能直接写 Mermaid，源文件放 tools/fig/mmd/，用 mmshot.mjs 生成 PNG')
if t.count('```') % 2: errs.append('代码块 ``` 不成对')
for w in ['强大', '优雅', '丝滑', '开箱即用', '赋能', '以此类推', '同理可得']:
    if w in t: errs.append('禁用词 ' + w)
print(f.name, len(t.splitlines()), '行，图', len(imgs), '张')
print('\n'.join(errs) if errs else '检查通过')
sys.exit(1 if errs else 0)
