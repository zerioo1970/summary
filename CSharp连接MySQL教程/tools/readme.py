"""根据 docs/ 下已写好的章节，更新 README 的目录链接和进度表。用法：python3 tools/readme.py"""
import re, pathlib, urllib.parse
root = pathlib.Path(__file__).resolve().parent.parent
readme = root / 'README.md'
t = readme.read_text(encoding='utf-8')
done = {}
for f in (root / 'docs').glob('第*章-*.md'):
    done[int(re.match(r'第(\d+)章', f.name).group(1))] = f.name
for f in (root / 'docs').glob('附录*-*.md'):
    done[f.name[2]] = f.name
def link(name): return 'docs/' + urllib.parse.quote(name)
# 目录：「N. **标题**：说明」→「N. **[标题](链接)**：说明」
def rep(m):
    n = int(m.group(1)); title = re.sub(r'^\[(.*)\]\(.*\)$', r'\1', m.group(2))
    return f'{n}. **[{title}]({link(done[n])})**' if n in done else f'{n}. **{title}**'
t = re.sub(r'^(\d+)\. \*\*(.+?)\*\*(?=：)', rep, t, flags=re.M)
def rep_apx(m):
    k = m.group(1); title = re.sub(r'^\[(.*)\]\(.*\)$', r'\1', m.group(2))
    return f'- {k}. [{title}]({link(done[k])})' if k in done else f'- {k}. {title}'
t = re.sub(r'^- ([A-E])\. (\[[^\]]+\]\([^)]+\)|[^（\n]+)', rep_apx, t, flags=re.M)
# 进度表：「| 部分 | a–b | 状态 |」
def prog(m):
    a, b = int(m.group(2)), int(m.group(3)); n = sum(1 for i in range(a, b + 1) if i in done); total = b - a + 1
    s = '✅' if n == total else ('📝' if n == 0 else f'✍ {n}/{total}')
    return f'| {m.group(1)} | {a}–{b} | {s} |'
t = re.sub(r'^\| (\S+ [^|]+?) \| (\d+)–(\d+) \| [^|]+ \|$', prog, t, flags=re.M)
readme.write_text(t, encoding='utf-8')
print('已写', sorted(k for k in done if isinstance(k, int)), sorted(k for k in done if isinstance(k, str)))
