# 读出 PDF 书签里每一章（第二层书签）的页码，写成 JSON，供第二遍生成目录用。
import json, sys
from pypdf import PdfReader

r = PdfReader(sys.argv[1])
out = {}

def walk(items, depth):
    for it in items:
        if isinstance(it, list):
            walk(it, depth + 1)
        elif depth == 1:
            out[it.title.strip()] = r.get_destination_page_number(it) + 1

walk(r.outline, 0)
json.dump(out, open(sys.argv[2], 'w'), ensure_ascii=False, indent=0)
print('章数', len(out), '总页数', len(r.pages))
