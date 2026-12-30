"""把 tools/tpl/*.md 渲染成 docs/*.md：{{code/路径}} 替换为该文件的完整内容。

用法：python3 tools/render.py ch13-list-member-ids
这样正文里的代码块和 code/ 下实测过的文件逐字一致。
"""
import pathlib, re, sys

root = pathlib.Path(__file__).resolve().parent.parent
for name in sys.argv[1:]:
    tpl = (root / "tools" / "tpl" / f"{name}.md").read_text(encoding="utf-8")

    def sub(m):
        return (root / m.group(1)).read_text(encoding="utf-8").rstrip("\n")

    out = re.sub(r"\{\{(code/[^}]+)\}\}", sub, tpl)
    (root / "docs" / f"{name}.md").write_text(out, encoding="utf-8")
    print("rendered", name, len(out.splitlines()), "lines")
