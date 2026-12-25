#!/usr/bin/env python3
"""一章写完后：python3 tools/finish.py 14
1. 运行 check.py 和 linkcheck.py，有问题就停
2. README 目录里把这一章改成链接
3. 按已有的正文文件重算进度表
4. git commit + push
"""
import os, re, sys, subprocess
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
nn = sys.argv[1]
key = f'第{int(nn):02d}章' if nn.isdigit() else f'附录{nn}'
if not [f for f in os.listdir(DOCS) if f.startswith(key + '-')]:
    print('正文文件还不存在：', key); sys.exit(1)
for tool in ('check.py', 'linkcheck.py'):
    r = subprocess.run([sys.executable, os.path.join(ROOT, 'tools', tool), key], capture_output=True, text=True, timeout=170)
    print(r.stdout.strip().split('\n')[-1])
    if r.returncode:
        print(r.stdout); sys.exit(1)
fn = [f for f in os.listdir(DOCS) if f.startswith(key + '-')][0]
title = None
p = os.path.join(ROOT, 'README.md')
s = open(p, encoding='utf-8').read()
s = re.sub(r'^- (' + key + r'　[^\n\[\]]+)$', lambda m: f'- [{m.group(1)}](docs/{fn})', s, flags=re.M)
done = set(int(f[1:3]) for f in os.listdir(DOCS) if re.match(r'第\d\d章', f))
apx = set(f[2] for f in os.listdir(DOCS) if f.startswith('附录'))
def status(a, b):
    got = [i for i in range(a, b + 1) if i in done]
    if len(got) == b - a + 1: return '✅ 已完成'
    if not got: return '⏳ 未开始'
    return f'🚧 第 {a:02d}–{max(got):02d} 章已完成'
def row(m):
    a, b = int(m.group(2)), int(m.group(3))
    return f'| {m.group(1)} | 第 {m.group(2)}–{m.group(3)} 章 | {status(a, b)} |'
s = re.sub(r'^\| (.+?) \| 第 (\d\d)–(\d\d) 章 \| [^|]+ \|$', row, s, flags=re.M)
s = re.sub(r'^\| 附录 \| A–E \| [^|]+ \|$', '| 附录 | A–E | ' + ('✅ 已完成' if len(apx) == 5 else ('⏳ 未开始' if not apx else '🚧 已完成 ' + '、'.join(sorted(apx)))) + ' |', s, flags=re.M)
open(p, 'w', encoding='utf-8').write(s)
title = fn[:-3]
os.chdir(os.path.dirname(ROOT))
subprocess.run(['git', 'add', '-A'], check=True)
subprocess.run(['git', 'commit', '-qm', f'Teams世纪互联版教程：{title.replace("-", " ", 1)}'], check=True)
r = subprocess.run(['git', 'push', '-q'], timeout=90)
print('pushed' if r.returncode == 0 else 'PUSH FAILED')
