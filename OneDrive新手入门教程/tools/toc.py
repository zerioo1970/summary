#!/usr/bin/env python3
# 按 docs/ 里已经写好的章节，重写 详细目录.md（小节、配图数量、常见问题）。用法：python3 tools/toc.py
import glob, os, re, urllib.parse
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PARTS = [(1, '第一部分　认识 OneDrive'), (4, '第二部分　第一次使用'), (9, '第三部分　日常存文件'),
         (14, '第四部分　和同事共享'), (17, '第五部分　同步的处理方法'), (22, '第六部分　删除和找回'),
         (25, '第七部分　使用要求'), (26, '第八部分　故障处理')]
LAST = 27
out = ['# OneDrive 新手入门教程（世纪互联版）详细目录', '',
       '每章约 15 分钟（第 27 章是查阅用的，遇到哪个看哪个）。每章固定结构：这一章解决什么问题 → 开始之前 → 小节（编号步骤 + 示意图 + 看到什么算做对）→ ⚠ 常见问题 → 📌 一句话总结 → 下一章。',
       '', '本页由 `tools/toc.py` 按正文生成，列出每章的小节、配图数量和常见问题。', '']
starts = dict(PARTS)
for f in sorted(glob.glob(f'{ROOT}/docs/第*.md')):
    n = int(re.search(r'第(\d+)章', f).group(1)); t = open(f, encoding='utf-8').read()
    if n in starts:
        out += ['---', '', f'## {starts[n]}', '']
        if n == 17: out += ['本部分每章都写清：**做完以后，电脑上的文件会怎样、云上的文件会怎样**，并配一张"做之前 / 做之后"对照图。', '']
    title = t.splitlines()[0].lstrip('# ').strip()
    out.append(f'### [{title}](docs/{urllib.parse.quote(os.path.basename(f))})'); out.append('')
    for s in re.findall(r'^## (\d+\.\d+ .+)$', t, re.M): out.append(f'- {s}')
    imgs = len(re.findall(r'!\[[^\]]*\]\(images/', t)); mm = t.count('```mermaid')
    out.append(f'- 配图：示意图 {imgs} 张，流程图 {mm} 个')
    qs = re.findall(r'^### 问题 \d+：(.+)$', t, re.M)
    if qs: out.append('- ⚠ 常见问题：' + '；'.join(qs))
    out.append('')
out += ['---', '', '## 附录', '']
for f in sorted(glob.glob(f'{ROOT}/docs/附录*.md')):
    t = open(f, encoding='utf-8').read(); title = t.splitlines()[0].lstrip('# ').strip()
    out.append(f'### [{title}](docs/{urllib.parse.quote(os.path.basename(f))})'); out.append('')
    for s in re.findall(r'^## (.+)$', t, re.M):
        if s != '下一章': out.append(f'- {s}')
    out.append('')
open(f'{ROOT}/详细目录.md', 'w', encoding='utf-8').write('\n'.join(out))
print('详细目录.md 已更新')

# ---- 重写 README 的「进度」和「目录」两节 ----
rd = f'{ROOT}/README.md'; R = open(rd, encoding='utf-8').read()
docs = {int(re.search(r'第(\d+)章', f).group(1)): f for f in glob.glob(f'{ROOT}/docs/第*.md')}
bounds = [s for s, _ in PARTS] + [LAST + 1]
prog = ['## 进度', '', '| 部分 | 章节 | 状态 |', '|---|---|---|']
toc = ['## 目录', '']
for i, (s, name) in enumerate(PARTS):
    e = bounds[i + 1] - 1; short = name.replace('部分', '', 1).replace('第', '', 1)
    rng = f'第 {s:02d} 章' if s == e else f'第 {s:02d}–{e:02d} 章'
    ok = all(n in docs for n in range(s, e + 1))
    prog.append(f'| {short} | {rng} | {"✅ 已完成" if ok else "✍ 编写中"} |')
    toc += [f'### {name}']
    for n in range(s, e + 1):
        if n in docs:
            f = docs[n]; title = open(f, encoding='utf-8').readline().lstrip('# ').strip()
            toc.append(f'- [{title}](docs/{urllib.parse.quote(os.path.basename(f))}) ✅')
    toc.append('')
apx = sorted(glob.glob(f'{ROOT}/docs/附录*.md'))
prog.append(f'| 附录 | 附录 A–B | ✅ 已完成 |'); prog.append('')
toc.append('### 附录')
for f in apx:
    title = open(f, encoding='utf-8').readline().lstrip('# ').strip()
    toc.append(f'- [{title}](docs/{urllib.parse.quote(os.path.basename(f))}) ✅')
R = re.sub(r'## 进度\n[\s\S]*?(?=## 目录)', '\n'.join(prog) + '\n', R)
R = re.sub(r'## 目录\n[\s\S]*$', '\n'.join(toc) + '\n', R)
open(rd, 'w', encoding='utf-8').write(R)
print('README.md 已更新')
