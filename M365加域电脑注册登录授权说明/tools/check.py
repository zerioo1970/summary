#!/usr/bin/env python3
"""检查正文：python3 tools/check.py [第NN章 ...]（不带参数检查全部）

检查项：
1. 文件名和 H1 一致，并且和 README 目录里的标题一致
2. 必需的二级标题都有，顺序正确
3. 「⚠ 常见问题」里每个 ### 问题都有 现象/原因/处理步骤/怎样算处理好/怎样预防
4. 图片文件存在，图片下一行是图注且含「示意图」；图片有对应的 HTML 源文件
5. 指向其他章节的链接文件存在（中文文件名链接要 percent-encode 或原样都可以）
6. 不残留「待核实」「TODO」等字样；HTML 图里没有 emoji
"""
import os, re, sys, urllib.parse
from html import unescape as html_unescape

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
SRC = os.path.join(ROOT, 'tools', 'fig', 'src')

readme = open(os.path.join(ROOT, 'README.md'), encoding='utf-8').read()
titles = {}
for m in re.finditer(r'^- \[?(第(\d\d)章|附录([A-F])|第三部分导读)　([^\]\n：]+)', readme, re.M):
    titles[m.group(1)] = m.group(4).strip()

EXPECTED = set(k + '-' + re.sub(r'[\s/\\:*?"<>|#]', '', v) + '.md' for k, v in titles.items())
REQ = ['这一章解决什么问题', '开始之前', '⚠ 常见问题', '📌 一句话总结', '参考资料', '下一章']
REQ_APX = ['这个附录有什么用', '参考资料']
PROB = ['现象', '原因', '处理步骤', '怎样算处理好', '怎样预防']
EMOJI = re.compile('[\U0001F300-\U0001FAFF\u2600-\u27BF\u2B50\u2705\u274C]')

def check(fn):
    errs = []
    p = os.path.join(DOCS, fn)
    text = open(p, encoding='utf-8').read()
    lines = text.split('\n')
    key = fn.split('-')[0]
    want = titles.get(key)
    h1 = lines[0]
    if want is None:
        errs.append(f'README 目录里没有 {key}')
    else:
        exp_h1 = f'# {key}　{want}'
        if h1 != exp_h1:
            errs.append(f'H1 应为「{exp_h1}」，实际「{h1}」')
        exp_fn = key + '-' + re.sub(r'[\s/\\:*?"<>|#]', '', want) + '.md'
        if fn != exp_fn:
            errs.append(f'文件名应为 {exp_fn}')
    h2 = [l[3:].strip() for l in lines if l.startswith('## ')]
    req = REQ_APX if key.startswith('附录') else (['这一部分怎样用', '⚠ 常见问题', '📌 一句话总结', '参考资料', '下一章'] if key == '第三部分导读' else REQ)
    pos = []
    for r in req:
        if r not in h2:
            errs.append(f'缺少二级标题「## {r}」')
        else:
            pos.append(h2.index(r))
    if pos != sorted(pos):
        errs.append('必需的二级标题顺序不对')
    # 常见问题小节
    if '⚠ 常见问题' in h2:
        s = text.split('## ⚠ 常见问题', 1)[1].split('\n## ', 1)[0]
        probs = re.split(r'^### ', s, flags=re.M)[1:]
        if not probs:
            errs.append('「⚠ 常见问题」里没有 ### 问题')
        for pr in probs:
            name = pr.split('\n', 1)[0]
            for w in PROB:
                if not re.search(r'\*\*' + w + r'\*\*', pr):
                    errs.append(f'常见问题「{name}」缺少 **{w}**')
    # 图片
    for i, l in enumerate(lines):
        for m in re.finditer(r'!\[([^\]]*)\]\(([^)]+)\)', l):
            img = urllib.parse.unquote(m.group(2))
            ip = os.path.normpath(os.path.join(DOCS, img))
            if not os.path.exists(ip):
                errs.append(f'第 {i+1} 行图片不存在：{img}')
            base = os.path.splitext(os.path.basename(img))[0]
            if not os.path.exists(os.path.join(SRC, base + '.html')):
                errs.append(f'图片没有 HTML 源文件：{base}.html')
            nxt = lines[i+1] if i + 1 < len(lines) else ''
            nxt2 = lines[i+2] if i + 2 < len(lines) else ''
            cap = nxt if nxt.strip() else nxt2
            if '示意图' not in cap:
                errs.append(f'第 {i+1} 行图片下面缺少含「示意图」的图注')
            if not m.group(1).strip():
                errs.append(f'第 {i+1} 行图片缺少替代文字')
    # 链接
    for i, l in enumerate(lines):
        for m in re.finditer(r'(?<!!)\[[^\]]*\]\(([^)#]+\.md)(#[^)]*)?\)', l):
            tgt = urllib.parse.unquote(m.group(1))
            if tgt.startswith('http'):
                continue
            if not os.path.exists(os.path.normpath(os.path.join(DOCS, tgt))) and tgt not in EXPECTED:
                errs.append(f'第 {i+1} 行链接文件不存在：{tgt}')
    for w in ['待核实', 'TODO', 'TBD', '（待补）']:
        if w in text:
            errs.append(f'残留「{w}」')
    return errs

def load_cmap():
    sys.path.insert(0, '/projects/sandbox/.tools/py')
    try:
        from fontTools.ttLib import TTFont
    except ImportError:
        return None
    import glob
    cm = set()
    for f in glob.glob('/projects/sandbox/.tools/home/.fonts/*.otf') + glob.glob('/usr/share/fonts/google-noto-vf/NotoSans*.ttf'):
        cm |= set(TTFont(f).getBestCmap().keys())
    return cm
CMAP = load_cmap()

def check_html(prefix):
    errs = []
    for f in sorted(os.listdir(SRC)):
        if prefix and not f.startswith(prefix):
            continue
        t = open(os.path.join(SRC, f), encoding='utf-8').read()
        if CMAP:
            vis = re.sub(r'<style.*?</style>|<[^>]+>', '', t, flags=re.S)
            vis += ''.join(re.findall(r'content:\s*"([^"]*)"', t))
            miss = sorted(set(c for c in html_unescape(vis) if ord(c) > 127 and ord(c) not in CMAP and not c.isspace()))
            if miss:
                errs.append(f'{f} 里有字体不支持的字符（会显示成方框）：{"".join(miss)}')
        if EMOJI.search(t):
            errs.append(f'{f} 里有 emoji：{EMOJI.findall(t)[:5]}')
        if 'id="fig"' not in t:
            errs.append(f'{f} 缺少 id="fig"')
        if not os.path.exists(os.path.join(DOCS, 'images', f[:-5] + '.png')):
            errs.append(f'{f} 还没有截图')
    return errs

def main():
    args = sys.argv[1:]
    files = sorted(f for f in os.listdir(DOCS) if f.endswith('.md'))
    if args:
        files = [f for f in files if any(f.startswith(a) for a in args)]
    total = 0
    used = set()
    for fn in files:
        e = check(fn)
        t = open(os.path.join(DOCS, fn), encoding='utf-8').read()
        used |= set(os.path.splitext(os.path.basename(urllib.parse.unquote(x)))[0] for x in re.findall(r'\]\((images/[^)]+)\)', t))
        n = len(t.split('\n'))
        imgs = len(re.findall(r'!\[', t))
        print(('✗ ' if e else '✓ ') + f'{fn}（{n} 行，{imgs} 张图）')
        for x in e:
            print('   - ' + x)
        total += len(e)
    prefixes = [('ch' + re.match(r'第(\d\d)章', a).group(1)) if re.match(r'第(\d\d)章', a) else ('apx' + a[-1] if a.startswith('附录') else a) for a in args] or ['']
    for pre in prefixes:
        for x in check_html(pre):
            print('✗ ' + x); total += 1
        for f in sorted(os.listdir(SRC)):
            b = f[:-5]
            if (not pre or f.startswith(pre)) and b not in used and files:
                print(f'✗ {f} 没有被正文引用'); total += 1
    print('问题数：', total)
    sys.exit(1 if total else 0)

main()
