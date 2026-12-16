"""生成第 24–26 章实测用的小文件（沙箱里没有现成的图片和 Office 文件）。

读者不需要运行它：用自己电脑上的任意 PNG 截图、Excel、PDF 改成同样的文件名即可。
用法：python3 make-files.py   （在本目录运行，只用 Python 标准库）
生成：
  sales-chart.png   240×140 的柱状图（第 24、25 章）
  price-list.pdf    一页的 PDF（第 24 章练习 1）
  ../../ch25/files/sales-chart.png、report-20261216.png
  ../../ch26/files/销售日报.xlsx、价格表.xlsx、价格表.zip
"""
import pathlib, struct, zipfile, zlib

here = pathlib.Path(__file__).resolve().parent


def png(path, bars, color):
    w, h = 240, 140
    rows = []
    for y in range(h):
        row = bytearray([0])                      # 每行开头的过滤类型 0
        for x in range(w):
            px = (255, 255, 255)
            if y == h - 10 or x == 10:
                px = (100, 116, 139)              # 坐标轴
            for i, v in enumerate(bars):
                x0 = 25 + i * 42
                if x0 <= x < x0 + 28 and h - 10 - v <= y < h - 10:
                    px = color
            row += bytes(px)
        rows.append(bytes(row))
    raw = zlib.compress(b"".join(rows), 9)

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)

    data = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", raw) + chunk(b"IEND", b""))
    path.write_bytes(data)


def pdf(path, text):
    content = f"BT /F1 24 Tf 72 720 Td ({text}) Tj ET".encode()
    objs = [b"<< /Type /Catalog /Pages 2 0 R >>",
            b"<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            b"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            b"<< /Length %d >>\nstream\n" % len(content) + content + b"\nendstream",
            b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"]
    out = bytearray(b"%PDF-1.4\n")
    offs = []
    for i, o in enumerate(objs, 1):
        offs.append(len(out))
        out += b"%d 0 obj\n" % i + o + b"\nendobj\n"
    xref = len(out)
    out += b"xref\n0 %d\n0000000000 65535 f \n" % (len(objs) + 1)
    for o in offs:
        out += b"%010d 00000 n \n" % o
    out += b"trailer\n<< /Size %d /Root 1 0 R >>\nstartxref\n%d\n%%%%EOF\n" % (len(objs) + 1, xref)
    path.write_bytes(bytes(out))


def xlsx(path, rows):
    def cell(v):
        if isinstance(v, (int, float)):
            return f"<c><v>{v}</v></c>"
        return f'<c t="inlineStr"><is><t>{v}</t></is></c>'
    sheet = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
             '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>'
             + "".join(f'<row r="{i}">' + "".join(cell(v) for v in r) + "</row>" for i, r in enumerate(rows, 1))
             + "</sheetData></worksheet>")
    files = {
        "[Content_Types].xml": '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>',
        "_rels/.rels": '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>',
        "xl/workbook.xml": '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Sheet1" sheetId="1" r:id="rId1"/></sheets></workbook>',
        "xl/_rels/workbook.xml.rels": '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>',
        "xl/worksheets/sheet1.xml": sheet,
    }
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as z:
        for name, text in files.items():
            info = zipfile.ZipInfo(name, (2026, 12, 16, 8, 0, 0))   # 固定时间，每次生成的字节一样
            info.compress_type = zipfile.ZIP_DEFLATED
            z.writestr(info, text)


ch25 = here.parent.parent / "ch25" / "files"
ch26 = here.parent.parent / "ch26" / "files"
ch25.mkdir(parents=True, exist_ok=True)
ch26.mkdir(parents=True, exist_ok=True)

png(here / "sales-chart.png", [60, 95, 80, 115, 70], (37, 99, 235))
pdf(here / "price-list.pdf", "Price List 2026-12")
png(ch25 / "sales-chart.png", [60, 95, 80, 115, 70], (37, 99, 235))
png(ch25 / "report-20261216.png", [40, 70, 100, 85, 120], (5, 150, 105))
xlsx(ch26 / "销售日报.xlsx", [["日期", "销售员", "金额"], ["2026-12-16", "张三", 12800], ["2026-12-16", "李四", 9600]])
xlsx(ch26 / "价格表.xlsx", [["型号", "单价"], ["US-200", 86000], ["US-300", 128000]])
with zipfile.ZipFile(ch26 / "价格表.zip", "w", zipfile.ZIP_DEFLATED) as z:
    info = zipfile.ZipInfo("价格表.txt", (2026, 12, 16, 8, 0, 0))
    z.writestr(info, "型号,单价\nUS-200,86000\nUS-300,128000\n")
for p in [*here.glob("*.p*"), *ch25.glob("*.png"), *ch26.glob("*.*")]:
    if p.suffix != ".py":
        print(p.relative_to(here.parent.parent), p.stat().st_size, "bytes")
