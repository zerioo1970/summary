#!/usr/bin/env python3
# 按 docs/ 里已经写好的章节，重写 详细目录.md（小节、配图数量、常见问题）。用法：python3 tools/toc.py
import glob, os, re, urllib.parse
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PARTS = [(1, '第一部分　认识 OneDrive'), (4, '第二部分　第一次使用'), (8, '第三部分　日常存文件'),
         (13, '第四部分　和同事共享'), (16, '第五部分　同步的处理方法'), (21, '第六部分　删除和找回'),
         (24, '第七部分　使用要求'), (25, '第八部分　故障处理')]
out = ['# OneDrive 新手入门教程（世纪互联版）详细目录', '',
       '每章约 15 分钟（第 26 章是查阅用的，遇到哪个看哪个）。每章固定结构：这一章解决什么问题 → 开始之前 → 小节（编号步骤 + 示意图 + 看到什么算做对）→ ⚠ 常见问题 → 📌 一句话总结 → 下一章。',
       '', '本页由 `tools/toc.py` 按正文生成，列出每章的小节、配图数量和常见问题。', '']
starts = dict(PARTS)
for f in sorted(glob.glob(f'{ROOT}/docs/第*.md')):
    n = int(re.search(r'第(\d+)章', f).group(1)); t = open(f, encoding='utf-8').read()
    if n in starts:
        out += ['---', '', f'## {starts[n]}', '']
        if n == 16: out += ['本部分每章都写清：**做完以后，电脑上的文件会怎样、云上的文件会怎样**，并配一张"做之前 / 做之后"对照图。', '']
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
