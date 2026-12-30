#!/usr/bin/env python3
"""从完整版生成简化版的「故障」章节和附录：python3 tools/simplify.py

简化版放在 简化版/ 下。第 1–3 章、故障定位（故障00）、README 是手写的，不由本脚本生成；
本脚本只做两件事：
1. 把完整版第 11–22 章各取「现象 / 原因 / 处理步骤 / 怎样算处理好」四节，生成 简化版/docs/故障01–12；
   第 12 章常见问题里的「错误代码 20、17、0」单独生成故障13。
2. 把完整版附录 D（IT 后台操作）、附录 B（网址清单）复制成简化版附录 A、B。
所有章节引用改成简化版的编号；简化版没有的内容改成「完整版第 N 章」并链接到完整版文件。
改了完整版第 11–22 章或附录 B、D 以后，重新运行本脚本。
"""
import os, re, glob

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FULL = os.path.join(ROOT, 'docs')
OUT = os.path.join(ROOT, '简化版', 'docs')
os.makedirs(OUT, exist_ok=True)

def full(name_glob):
    return os.path.basename(glob.glob(os.path.join(FULL, name_glob))[0])

FAULT = {}          # 完整版章号 -> (故障号, 简化版文件名, 标题)
for n in range(11, 23):
    fn = full(f'第{n}章-*.md')
    title = open(os.path.join(FULL, fn), encoding='utf-8').readline()[2:].strip().split('　', 1)[1]
    k = n - 10
    FAULT[n] = (k, f'故障{k:02d}-' + fn.split('-', 1)[1], title)
EDGE = (13, '故障13-Edge登录提示错误代码20、17、0.md', 'Edge 头像登录时提示「目前无法使你登录」，错误代码 20、17、0')
APX = {'D': ('A', '附录A-给IT管理员的后台操作.md'), 'B': ('B', '附录B-世纪互联版网址清单.md')}

# 完整版中，内容已经并入简化版第 1–3 章的位置
SECT = {('2', '2.1'): ('第 3 章 3.1 节', '第3章-安装Office.md'),
        ('2', '2.2'): ('第 1 章 1.3 节', '第1章-原理.md'),
        ('2', '2.3'): ('第 2 章 2.2 节', '第2章-流程和确认方法.md'),
        ('23', '23.7'): ('第 3 章 3.3 节', '第3章-安装Office.md'),
        ('9', '9.3'): ('第 3 章 3.1 节', '第3章-安装Office.md'),
        ('9', '9.4'): ('第 3 章 3.1 节', '第3章-安装Office.md')}

def fix(text, cur=None):
    """把完整版的章节引用改成简化版的。cur 是当前所在的完整版章号（11–22），用来处理「本章」。"""
    # 1. 链接目标
    def link(m):
        label, tgt = m.group(1), m.group(2)
        if tgt.startswith('http') or tgt.startswith('#'):
            return m.group(0)
        mm = re.match(r'第(\d\d)章-', tgt)
        if mm and 11 <= int(mm.group(1)) <= 22:
            return f'[{label}]({FAULT[int(mm.group(1))][1]})'
        ma = re.match(r'附录([A-F])-', tgt)
        if ma and ma.group(1) in APX:
            return f'[{label}]({APX[ma.group(1)][1]})'
        if tgt.startswith('第三部分导读'):
            return f'[{label}](故障00-故障定位.md)'
        return f'[{label}](../../docs/{tgt})'
    text = re.sub(r'(?<!!)\[([^\]]*)\]\(([^)]+)\)', link, text)
    text = text.replace('](images/', '](../../docs/images/')
    # 2. 已经并入简化版的小节
    keep = []   # 已经是简化版编号的文字，先换成占位符，避免后面再被改成「完整版」
    for (ch, sec), (new, _) in SECT.items():
        def ph(m, new=new):
            keep.append(new); return f'\x00{len(keep) - 1}\x00'
        text = re.sub(rf'第 {ch} 章 {re.escape(sec)} 节', ph, text)
    text = text.replace('第三部分导读', '故障定位').replace('第三部分', '故障部分')
    # 3. 「N.x 节」：N 是故障章节时，换成故障号和小节名
    names = {'1': '现象', '2': '原因', '3': '处理步骤', '4': '怎样算处理好'}
    def sec(m):
        pre, n, x = m.group(1) or '', int(m.group(2)), m.group(3)
        if 11 <= n <= 22:
            k = FAULT[n][0]
            if x in names:
                return f'故障 {k} 的「{names[x]}」'
            return f'完整版第 {n} 章 {n}.{x} 节'
        return f'{pre}{n}.{x} 节'
    text = re.sub(r'(第 \d+ 章 )?(\d+)\.(\d+) 节', lambda m: sec(m) if 11 <= int(m.group(2)) <= 22 else m.group(0), text)
    # 4. 「第 N 章」
    def chap(m):
        n = int(m.group(1))
        if 11 <= n <= 22:
            return f'故障 {FAULT[n][0]}'
        return f'完整版第 {n} 章'
    def one(n):
        return f'故障 {FAULT[n][0]}' if 11 <= n <= 22 else f'完整版第 {n} 章'
    # 「第 6、14 章」「第 10、23 章」这类多章号
    text = re.sub(r'(?<!完整版)第 (\d+(?:、\d+)+) 章', lambda m: '、'.join(one(int(x)) for x in m.group(1).split('、')), text)
    text = re.sub(r'(?<!完整版)第 (\d+)–(\d+) 章', lambda m: f'完整版第 {m.group(1)}–{m.group(2)} 章', text)
    text = re.sub(r'(?<!完整版)第 (\d+) 章', chap, text)
    # 5. 附录
    def apx(m):
        x = m.group(1)
        if x in APX:
            y = APX[x][0]
            return '附录 ' + y + (m.group(2).replace(x + '.', y + '.') if m.group(2) else '')
        if x == 'F':
            return '第 3 章 3.2 节（一键检查脚本）'
        if x == 'A':
            return '第 2 章 2.3 节'
        if x == 'C':
            return '第 2 章 2.2 节'
        return '完整版附录 ' + x
    text = re.sub(r'(?<!# )附录 ?([A-F])( 的 [A-F]\.\d+ 节)?', apx, text)
    text = re.sub(r'(故障 \d+)第', r'\1 处理步骤第', text)
    text = re.sub(r'(故障 \d+)(?=[\u4e00-\u9fff])(?!的)', r'\1 ', text)
    text = re.sub(r'\x00(\d+)\x00', lambda m: keep[int(m.group(1))], text)
    text = text.replace('本章第', '本故障「处理步骤」第')
    if cur:
        text = text.replace('本章常见问题', f'完整版第 {cur} 章常见问题')
    return text

def sections(text):
    out = {}
    for part in re.split(r'^## ', text, flags=re.M)[1:]:
        head, _, body = part.partition('\n')
        out[head.strip()] = body.strip('\n')
    return out

for n, (k, fn, title) in FAULT.items():
    t = open(os.path.join(FULL, full(f'第{n}章-*.md')), encoding='utf-8').read()
    lines = t.split('\n')
    where = next((l for l in lines if l.startswith('> 出问题的环节')), '')
    secs = sections(t)
    md = [f'# 故障 {k}　{title}', '']
    if where:
        where = fix(where.split('｜')[0], n).replace('（第 1 章 1.3 节）', '（第 1 章 1.3 节的流程图）')
        md += [where, '']
    for x, name in [('1', '现象'), ('2', '原因'), ('3', '处理步骤'), ('4', '怎样算处理好')]:
        key = next(h for h in secs if h.startswith(f'{n}.{x} '))
        body = secs[key]
        body = re.sub(r'^### ', '#### ', body, flags=re.M)
        md += [f'## {name}', '', fix(body, n), '']
    md += [f'预防措施和更多相关情况，见完整版[第 {n} 章](../../docs/{full(f"第{n}章-*.md")})。', '']
    open(os.path.join(OUT, fn), 'w', encoding='utf-8').write('\n'.join(md))

# 故障13：完整版第 12 章常见问题里的 20、17、0
t = open(os.path.join(FULL, full('第12章-*.md')), encoding='utf-8').read()
qa = t.split('### Edge 头像登录时提示', 1)[1].split('\n## ', 1)[0]
def field(name):
    m = re.search(r'\*\*' + name + r'\*\*：(.*?)(?=\n\*\*[^*]+\*\*：|\Z)', qa, re.S)
    return m.group(1).strip() if m else ''
md = [f'# 故障 {EDGE[0]}　{EDGE[2]}', '',
      '> 出问题的环节：不在六个环节里，是 Edge 浏览器配置文件登录本身（世纪互联版账号支持有限）', '',
      '## 现象', '', fix(field('现象'), 12), '',
      '## 原因', '', fix(field('原因'), 12), '',
      '## 处理步骤', '', fix(field('处理步骤'), 12).replace('按第 1 步检查', '按故障 2「处理步骤」第 1 步检查').replace('按第 2 步查看', '按故障 2「处理步骤」第 2 步查看'), '',
      '## 怎样算处理好', '', fix(field('怎样算处理好'), 12), '',
      f'更多 Edge 相关情况，见[故障 2](故障02-{full("第12章-*.md").split("-", 1)[1]})。', '']
open(os.path.join(OUT, EDGE[1]), 'w', encoding='utf-8').write('\n'.join(md))

# 附录
for old, (new, fn) in APX.items():
    t = open(os.path.join(FULL, full(f'附录{old}-*.md')), encoding='utf-8').read()
    t = re.sub(r'^# 附录' + old, '# 附录' + new, t, count=1)       # 标题先改，避免被 fix 当成引用
    t = fix(t)
    t = re.sub(r'^## ' + old + r'\.', '## ' + new + '.', t, flags=re.M)
    t = re.sub(r'(?<![A-Za-z])' + old + r'\.(\d)', new + r'.\1', t)
    open(os.path.join(OUT, fn), 'w', encoding='utf-8').write(t)

print('已生成：', ', '.join(sorted(os.listdir(OUT))))
