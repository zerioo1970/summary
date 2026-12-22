#!/usr/bin/env python3
# 根据 docs/ 下已有的章节文件，更新 README 目录里的链接和进度表
import re, pathlib
R = pathlib.Path('/projects/sandbox/summary/浏览器WebAPI入门教程')
readme = (R / 'README.md').read_text()
docs = {int(m.group(1)): p.name for p in (R / 'docs').glob('第*章-*.md') if (m := re.match(r'第(\d+)章-', p.name))}
apps = {p.name[2].lower(): p.name for p in (R / 'docs').glob('附录*-*.md')}

def url(name):
    # 文件名里的括号会打断 Markdown 链接，写成 %28 %29
    return name.replace('(', '%28').replace(')', '%29')
titles = {}

def link_row(m):
    n, title, rest = int(m.group(1)), m.group(2), m.group(3)
    plain = re.sub(r'^\[(.*)\]\(.*\)$', r'\1', title)
    titles[n] = plain
    if n in docs:
        title = f'[{plain}](docs/{url(docs[n])})'
    return f'| {n} | {title} |{rest}'

readme = re.sub(r'^\| (\d+) \| ([^|]+?) \|(.*)$', link_row, readme, flags=re.M)

def link_app(m):
    k, title, rest = m.group(1), m.group(2), m.group(3)
    plain = re.sub(r'^\[(.*)\]\(.*\)$', r'\1', title)
    if k.lower() in apps:
        title = f'[{plain}](docs/{url(apps[k.lower()])})'
    return f'| {k} {title} |{rest}'
readme = re.sub(r'^\| ([ABC]) ([^|]+?) \|(.*)$', link_app, readme, flags=re.M)

done = sorted(docs)
nxt = next((n for n in range(1, 41) if n not in docs), None)
rows = ['| 章 | 状态 |', '|---|---|']
for n in range(1, 41):
    t = f'第 {n} 章 {titles.get(n, "")}'
    if n in docs:
        rows.append(f'| {t} | ✅ |')
    elif n == nxt:
        rows.append(f'| **{t}** | **📝 当前** |')
    else:
        rows.append(f'| {t} | 📝 |')
for k, name in [('A', '用时再查的 Web API'), ('B', '常用 API 速查表'), ('C', '常见报错对照')]:
    rows.append(f'| 附录 {k} {name} | {"✅" if k.lower() in apps else "📝"} |')
table = '\n'.join(rows)
readme = re.sub(r'(## 进度表\n\n)(\|.*?\n)(?=\n## )', lambda m: m.group(1) + table + '\n', readme, flags=re.S)
(R / 'README.md').write_text(readme)
print('已完成章节:', done, ' 附录:', sorted(apps))
