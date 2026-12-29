#!/bin/bash
# 生成整份说明的 PDF：bash tools/pdf.sh
# 运行两遍：第一遍排版，读出每章所在页码；第二遍把页码写进目录。
# 读页码需要 PyMuPDF（PYMUPDF 指向安装目录，例如 pip install --target 某目录 pymupdf）
export HOME=/projects/sandbox/.tools/home
export PWCORE=$(npm root -g)/@playwright/mcp/node_modules/playwright-core
PYMUPDF=${PYMUPDF:-/projects/sandbox/.tools/pdfpy}
cd "$(dirname "$0")/.." || exit 1
PDF=M365加域电脑注册登录授权说明.pdf
timeout 170 node tools/pdf.mjs . || exit 1
PYTHONPATH=$PYMUPDF python3 -W ignore - "$PDF" .pdf-order.json .pdf-pages.json <<'PY' || exit 1
import sys, json, pymupdf
toc = [t for t in pymupdf.open(sys.argv[1]).get_toc() if t[0] == 1]
pages, used = {}, set()
for id_, title in json.load(open(sys.argv[2])):
    norm = lambda s: ''.join(s.split())
    for i, t in enumerate(toc):
        if i not in used and norm(t[1]) == norm(title.replace('<br/>', '')):
            pages[id_] = t[2]; used.add(i); break
order = json.load(open(sys.argv[2]))
# 部分标题（第一部分…、附录）和后面第一章在同一页
for k, (id_, title) in enumerate(order):
    if id_ not in pages and k + 1 < len(order) and order[k + 1][0] in pages:
        pages[id_] = pages[order[k + 1][0]]
for id_, title in order:
    if id_ not in pages: print('没找到页码：', title)
json.dump(pages, open(sys.argv[3], 'w'))
print('目录页码', len(pages), '项')
PY
PAGES=.pdf-pages.json timeout 170 node tools/pdf.mjs . || exit 1
rm -f .pdf-build.html .pdf-order.json .pdf-pages.json
