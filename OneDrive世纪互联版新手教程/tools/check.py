#!/usr/bin/env python3
# OneDrive世纪互联版新手教程/tools/check.py
# 检查一章是否符合本教程的写法要求。用法：python3 tools/check.py 01   （章号）
import re, sys, os, glob

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
SRC = os.path.join(ROOT, 'tools', 'fig', 'src')
NOTE = '示意图，与真实界面可能有细节差异'
SECTIONS = ['## 这一章解决什么问题', '## 开始之前', '## ⚠ 常见问题', '## 📌 一句话总结', '## 下一章']
BANNED = ['强大', '优雅', '丝滑', '开箱即用', '赋能', '以此类推', '同理可得', '留给读者', '其余略', '本章我们学习了']
EMOJI = re.compile('[\U0001F300-\U0001FAFF]')

def missing_glyphs(src):
    try:
        sys.path.insert(0, '/projects/sandbox/.tools/pylib')
        from fontTools.ttLib import TTFont
    except ImportError:
        return ''
    global _CMAP
    if '_CMAP' not in globals():
        _CMAP = TTFont('/projects/sandbox/.tools/home/.fonts/NotoSansSC.ttf').getBestCmap()
    body = re.sub(r'<style[\s\S]*?</style>|url\("data:[^)]*\)', '', src)
    body = re.sub(r'<[^>]+>', '', body)
    return ''.join(sorted({c for c in body if ord(c) > 127 and ord(c) not in _CMAP}))

def main(n):
    files = glob.glob(os.path.join(DOCS, f'第{n}章-*.md'))
    if len(files) != 1:
        print('找不到或有多个章节文件：', files); return 1
    path = files[0]
    text = open(path, encoding='utf-8').read()
    lines = text.splitlines()
    errs, warns = [], []

    # 1 标题和文件名一致
    m = re.match(rf'# 第{n}章　(.+)', lines[0])
    if not m:
        errs.append('第一行应为「# 第NN章　标题」')
    else:
        title = m.group(1)
        if os.path.basename(path) != f'第{n}章-{title}.md':
            errs.append(f'文件名与标题不一致：{os.path.basename(path)} / {title}')

    # 2 骨架顺序
    pos = []
    for s in SECTIONS:
        idx = next((i for i, l in enumerate(lines) if l.strip() == s), -1)
        if idx < 0: errs.append(f'缺少小节：{s}')
        pos.append(idx)
    real = [p for p in pos if p >= 0]
    if real != sorted(real): errs.append('骨架小节顺序不对')

    # 3 一句话总结 ≤ 40 字
    try:
        i = lines.index('## 📌 一句话总结')
        body = next(l for l in lines[i+1:] if l.strip())
        plain = re.sub(r'[*`>\s]', '', body)
        if len(plain) > 40: errs.append(f'一句话总结 {len(plain)} 字，超过 40 字')
    except (ValueError, StopIteration):
        pass

    # 4 常见问题：至少 2 个问题，问题按 现象/原因/处理步骤/怎样算处理好/怎样预防
    try:
        i = lines.index('## ⚠ 常见问题'); j = lines.index('## 📌 一句话总结')
        qs = [l for l in lines[i:j] if l.startswith('### ')]
        if len(qs) < 2: errs.append(f'常见问题只有 {len(qs)} 个（至少 2 个）')
        seg = '\n'.join(lines[i:j])
        for q in re.split(r'\n### ', seg)[1:]:
            for k in ['现象', '原因', '处理步骤', '怎样算处理好', '怎样预防']:
                if f'**{k}**' not in q:
                    errs.append(f'常见问题「{q.splitlines()[0][:20]}」缺少 **{k}**')
    except ValueError:
        pass

    # 5 图片：文件存在；界面示意图下一行要有注明
    imgs = re.findall(r'!\[([^\]]*)\]\((images/[^)]+)\)', text)
    for alt, rel in imgs:
        if not os.path.exists(os.path.join(DOCS, rel)):
            errs.append(f'图片不存在：{rel}')
        html = os.path.join(SRC, os.path.basename(rel).replace('.png', '.html'))
        if not os.path.exists(html):
            errs.append(f'图片没有对应的 HTML 源文件：{os.path.basename(html)}'); continue
        src = open(html, encoding='utf-8').read()
        if EMOJI.search(re.sub(r'<style[\s\S]*?</style>', '', src)):
            errs.append(f'{os.path.basename(html)} 里有 emoji（字体不支持）')
        bad = missing_glyphs(src)
        if bad: errs.append(f'{os.path.basename(html)} 里有字体缺少的字符：{bad}')
        is_ui = re.search(r'class="fig[^"]*\bui\b', src) is not None
        k = next(i for i, l in enumerate(lines) if rel in l)
        cap = next((l for l in lines[k+1:k+3] if l.strip()), '')
        if not cap.startswith('*图'):
            errs.append(f'图片下面缺少图注：{rel}')
        if is_ui and NOTE not in cap:
            errs.append(f'界面示意图的图注缺少「{NOTE}」：{rel}')
    # 6 Mermaid 方向
    for blk in re.findall(r'```mermaid\n([\s\S]*?)```', text):
        first = blk.strip().splitlines()[0]
        if re.search(r'\b(LR|RL)\b', first): errs.append('Mermaid 不能用 LR/RL：' + first)
        if re.search(r'^\s*direction\b', blk, re.M): errs.append('Mermaid 里不能用 direction')
        from collections import Counter
        src = Counter(m.group(1) for m in re.finditer(r'^\s*([A-Za-z0-9_]+)\b[^\n]*?(?:-->|-\.->|==>)', blk, re.M))
        for k, v in src.items():
            if v > 2: errs.append(f'Mermaid 节点 {k} 有 {v} 个分支（同层并列最多 2 个）')
        for lab in re.findall(r'\[\"?([^\]\"]+)\"?\]|\{\"?([^}\"]+)\"?\}', blk):
            for part in re.split(r'<br/>', ''.join(lab)):
                if len(re.sub(r'[A-Za-z0-9 .\-:/\\]', '', part)) > 20:
                    warns.append('Mermaid 标签一行超过 20 个中文字：' + part)
    # 7 禁用词
    for w in BANNED:
        if w in text: errs.append(f'出现禁用说法：{w}')
    # 8 统计
    n_mm = text.count('```mermaid')
    n_ui = sum(1 for _, r in imgs if os.path.exists(os.path.join(SRC, os.path.basename(r).replace('.png', '.html'))) and 'class="fig ui' in open(os.path.join(SRC, os.path.basename(r).replace('.png', '.html')), encoding='utf-8').read())
    print(f'{os.path.basename(path)}：{len(lines)} 行，图片 {len(imgs)} 张（界面示意图 {n_ui}），Mermaid {n_mm} 个')
    if n_mm == 0: warns.append('没有流程图（Mermaid）')
    if n_ui == 0: warns.append('没有界面示意图')
    for e in errs: print('  ✗', e)
    for w in warns: print('  ！', w)
    if not errs: print('  通过')
    return 1 if errs else 0

if __name__ == '__main__':
    sys.exit(main(sys.argv[1].zfill(2)))
