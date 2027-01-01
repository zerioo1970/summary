"""检查一章的骨架、图片、图注和参考答案隔离。用法：python3 tools/check.py 01"""
import re, sys, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
nn = sys.argv[1]
f = next((root / 'docs').glob(f'第{nn}章-*.md'))
t = f.read_text(encoding='utf-8')
errs = []
need = ['## 这一章学什么', '## 开始之前', '## ⚠ 常见问题', '## 🎯 动手练习', '## 📌 一句话总结', '## 下一章', '## 参考答案']
pos = [t.find(h) for h in need]
for h, p in zip(need, pos):
    if p < 0: errs.append('缺少小节 ' + h)
if all(p >= 0 for p in pos) and pos != sorted(pos): errs.append('小节顺序不对')
for img in re.findall(r'!\[[^\]]*\]\(([^)]+)\)', t):
    if not (f.parent / img).exists(): errs.append('图片不存在 ' + img)
# 每个问题要有五要素
for blk in re.split(r'\n### ', t.split('## ⚠ 常见问题')[1].split('## 🎯')[0])[1:]:
    for k in ['**现象**', '**原因**', '**处理步骤**', '**怎样算处理好**', '**怎样预防**']:
        if k not in blk: errs.append('常见问题「' + blk.splitlines()[0] + '」缺 ' + k)
# 参考答案前至少 30 个空行
m = re.search(r'\n((?:\n){30,})## 参考答案', t)
if not m: errs.append('参考答案前空行不足 30 行')
if '```mermaid' in t: errs.append('正文里不能直接写 Mermaid（GitHub 在国内常显示 Unable to render rich display），源文件放 tools/fig/mmd/，用 mmshot.mjs 生成 PNG')
if t.count('```') % 2: errs.append('代码块 ``` 不成对')
print(f.name, len(t.splitlines()), '行')
print('\n'.join(errs) if errs else '检查通过')
sys.exit(1 if errs else 0)
