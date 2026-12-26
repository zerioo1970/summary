# OneDrive世纪互联版新手教程/tools/pdf/pages.py
# 读 Chromium 生成的 PDF 里的命名目标（每个被目录链接的 id），输出 {id: 页码} 的 JSON。
import sys, json
from pypdf import PdfReader
r = PdfReader(sys.argv[1])
out = {}
for name, d in r.named_destinations.items():
    try:
        out[str(name).lstrip('/')] = r.get_destination_page_number(d) + 1
    except Exception:
        pass
print(json.dumps(out))
