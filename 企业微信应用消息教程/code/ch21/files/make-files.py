"""生成第 21 章实测用的小文件（沙箱里没有现成的 PDF 和 Office 文件）。

读者不需要运行它：用自己电脑上的任意 PDF、Excel 改成同样的文件名即可。
用法：python3 make-files.py   （在本目录运行，只用 Python 标准库）
销售日报.xlsx 借用《企业微信群聊会话教程》第 24 章 make-files.py 生成的文件。
"""
import pathlib, zipfile

here = pathlib.Path(__file__).resolve().parent


def pdf(path, text):
    content = f"BT /F1 20 Tf 72 720 Td ({text}) Tj ET".encode()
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


ch = here.parent
pdf(ch / "Step2-SafePayslip" / "工资条-张三-2026年11月.pdf", "Payslip 2026-11 zhangsan")
pdf(ch / "Answer1-Payslips" / "工资条-张三-2026年11月.pdf", "Payslip 2026-11 zhangsan")
pdf(ch / "Answer1-Payslips" / "工资条-李四-2026年11月.pdf", "Payslip 2026-11 lisi")
pdf(ch / "Answer2-SafeByName" / "报价单-示例客户.pdf", "Quotation US-300")
with zipfile.ZipFile(ch / "Step2-SafePayslip" / "价格表.zip", "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr(zipfile.ZipInfo("价格表.txt", (2026, 12, 16, 8, 0, 0)), "型号,单价\nUS-200,86000\nUS-300,128000\n")
for p in sorted(ch.glob("*/*.*")):
    if p.suffix in (".pdf", ".zip", ".xlsx"):
        print(p.relative_to(ch), p.stat().st_size, "bytes")
