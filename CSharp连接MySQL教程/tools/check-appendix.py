"""检查单个附录的标题、代码块、本地链接和禁用词。用法：python3 tools/check-appendix.py A"""
import pathlib, re, sys
root = pathlib.Path(__file__).resolve().parent.parent
letter = sys.argv[1].upper()
files = list((root / "docs").glob("附录%s-*.md" % letter))
if len(files) != 1:
    print("附录%s 文件数应为 1，实际为 %d" % (letter, len(files)))
    sys.exit(1)
f = files[0]
t = f.read_text(encoding="utf-8")
errs = []
if not t.startswith("# 附录 %s " % letter): errs.append("标题格式错误")
if t.count("```") % 2: errs.append("代码块 ``` 不成对")
for w in ["强大", "优雅", "丝滑", "开箱即用", "赋能", "以此类推", "同理可得"]:
    if w in t: errs.append("禁用词 " + w)
for target in re.findall(r"\[[^\]]+\]\(([^)]+)\)", t):
    if re.match(r"https?://", target) or target.startswith("#"): continue
    path = (f.parent / target.split("#", 1)[0]).resolve()
    if not path.exists(): errs.append("本地链接不存在 " + target)
for m in re.finditer(r"```\w*\n(?://|--|<!--|#) ?(code/[^\s]+)[^\n]*\n(.*?)```", t, re.S):
    path = root / m.group(1)
    body = m.group(0).split("\n", 1)[1].rsplit("```", 1)[0]
    if not path.exists(): errs.append("代码文件不存在 " + m.group(1))
    elif path.read_text(encoding="utf-8-sig").replace("\r\n", "\n") != body:
        errs.append("正文代码和文件不一致 " + m.group(1))
print(f.name, len(t.splitlines()), "行，表格行", sum(1 for x in t.splitlines() if x.startswith("|")))
print("\n".join(errs) if errs else "检查通过")
sys.exit(1 if errs else 0)
