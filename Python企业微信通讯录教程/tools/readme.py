"""把 README 目录里已写好的章改成链接，并更新进度表。用法：python3 tools/readme.py"""
import pathlib, re
root = pathlib.Path(__file__).resolve().parent.parent
p = root / "README.md"
t = p.read_text(encoding="utf-8")
done = []
for f in sorted((root / "docs").glob("第*.md")):
    n = int(re.match(r"第(\d+)章", f.name).group(1))
    done.append(n)
    t = re.sub(rf"^\| 第 {n} 章 ([^|\[]+?) \|", lambda m: f"| [第 {n} 章 {m.group(1)}](docs/{f.name}) |", t, flags=re.M)
for f in sorted((root / "docs").glob("附录*.md")):
    x = f.name[2]
    t = re.sub(rf"^\| 附录 {x} ([^|\[]+?) \|", lambda m: f"| [附录 {x} {m.group(1)}](docs/{f.name}) |", t, flags=re.M)
apx = len(list((root / "docs").glob("附录*.md")))
prog = f"| 第 1–18 章 | {'✅' if len(done) == 18 else f'已完成 {len(done)} 章' if done else '未开始'} |\n| 附录 | {'✅' if apx >= 2 else f'已完成 {apx} 个' if apx else '未开始'} |"
t = re.sub(r"\| 目录（本页.*?\n\| 第 1–16 章、附录 A \| .*?\|", "| 目录（本页 + [详细目录](详细目录.md)） | ✅ |\n" + prog, t, flags=re.S)
t = re.sub(r"\| 第 1–1[68] 章 \| [^\n]*\n\| 附录 \| [^\n]*", prog, t)
p.write_text(t, encoding="utf-8")
print("README 已更新：", done, "附录", apx)
