#!/usr/bin/env python3
# 检查 docs/第NN章-*.md 里带路径注释的代码块与 code/chNN/ 下文件逐字一致
# 用法：python3 check.py 02 [03 ...]
import re, sys, pathlib
R = pathlib.Path('/projects/sandbox/summary/浏览器WebAPI入门教程')
PREFIX = 'D:\\webapi-study\\WebApiStudy\\'
ok = True
for nn in sys.argv[1:]:
    docs = list((R / 'docs').glob(f'第{nn}章-*.md'))
    if not docs:
        print('找不到文档', nn); ok = False; continue
    doc = docs[0].read_text()
    n = 0
    for m in re.finditer(r'```(\w+)\n(.*?)```', doc, re.S):
        body = m.group(2)
        first = body.split('\n', 1)[0]
        mm = re.match(r'^(?:<!--|//|#)\s*(片段：)?(D:\\webapi-study\\\S+)', first)
        if not mm:
            continue
        frag, p = mm.group(1), mm.group(2)
        if p.startswith(PREFIX):
            rel = p[len(PREFIX):].replace('\\', '/')
        else:
            rel = p[len('D:\\webapi-study\\'):].replace('\\', '/').split('/', 1)[1]
        f = R / 'code' / f'ch{nn}' / rel
        if not f.exists():
            print(f'ch{nn} 缺文件', f); ok = False; continue
        text = f.read_text()
        n += 1
        if frag:
            rest = body.split('\n', 1)[1]
            if rest not in text:
                print(f'ch{nn} 片段不在文件里', rel); ok = False
        elif text != body:
            print(f'ch{nn} 不一致', rel); ok = False
    # 链接里的图片必须存在
    for img in re.findall(r'\]\((images/[^)]+)\)', doc):
        if not (R / 'docs' / img).exists():
            print(f'ch{nn} 缺图片', img); ok = False
    lines = doc.count('\n')
    print(f'ch{nn}: {n} 个代码块已核对，{lines} 行')
sys.exit(0 if ok else 1)
