#!/usr/bin/env python3
# 从完整版教程复用一张图：复制 HTML 源文件和 PNG，按本书章号改名。
# 用法：python3 tools/reuse.py 完整版图名 本书图名   （都不带扩展名）
# 例：  python3 tools/reuse.py ch16-02-文件状态图标大全 ch06-01-文件状态图标
# 完整版素材位置：环境变量 POOL，默认 /projects/sandbox/.tools/pool/OneDrive世纪互联版教程
import os, re, shutil, sys
POOL = os.environ.get('POOL', '/projects/sandbox/.tools/pool/OneDrive世纪互联版教程')
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for old, new in zip(sys.argv[1::2], sys.argv[2::2]):
    shutil.copy(f'{POOL}/tools/fig/src/{old}.html', f'{ROOT}/tools/fig/src/{new}.html')
    shutil.copy(f'{POOL}/docs/images/{old}.png', f'{ROOT}/docs/images/{new}.png')
    text = re.sub(r'<[^>]+>', ' ', open(f'{ROOT}/tools/fig/src/{new}.html', encoding='utf-8').read())
    refs = sorted(set(re.findall(r'第\s*\d+\s*章[^\s，。]*|\d+\.\d+\s*节|[（(]\d+\.\d+[）)]|图\s*\d+-\d+|问题\s*\d+', text)))
    print(f'{old} → {new}', ('  ⚠ 图里有章节引用：' + '、'.join(refs)) if refs else '')
