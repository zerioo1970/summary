# OneDrive世纪互联版新手教程/tools/pdf/post.py
# 生成 PDF 后的处理：去掉封面上的页码；把书签整理成「部分 → 章 → 节」三级。
import sys, json, warnings
warnings.filterwarnings('ignore')
import pymupdf as fitz
pdf, info = sys.argv[1], json.load(open(sys.argv[2], encoding='utf-8'))
d = fitz.open(pdf)
pg = info['pages']
# 1. 封面：盖住页脚
r = d[0].rect
d[0].draw_rect(fitz.Rect(0, r.height - 50, r.width, r.height), color=(1, 1, 1), fill=(1, 1, 1))
# 2. 书签：原书签里 h1（章）下面的 h2（节）保留，外面套一层「部分」
old = d.get_toc(simple=False)
sec = {}          # 章的起始页 -> 该章 h2 列表
cur = None
for lv, title, page, *_ in old:
    if lv == 1:
        cur = page; sec.setdefault(cur, [])
    elif lv == 2 and cur is not None:
        sec[cur].append((title, page))
toc = [[1, '封面', 1], [1, '目录', pg.get('toc', 2)], [1, '阅读说明', pg['intro']]]
for p in info['parts']:
    toc.append([1, p['title'], pg[p['id']]])
    for c in p['chs']:
        s = pg[c['id']]
        toc.append([2, c['title'], s])
        for t, page in sec.get(s, []):
            toc.append([3, t, page])
d.set_toc(toc)
d.save(pdf + '.tmp', garbage=3, deflate=True)
d.close()
import os; os.replace(pdf + '.tmp', pdf)
print('书签', len(toc), '条')
