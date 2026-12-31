"""把 tools/tpl/*.md 渲染到 docs/：{{code/路径}} 换成该文件的完整内容，保证正文代码和落盘文件逐字一致。

用法：python3 tools/render.py            渲染全部
      python3 tools/render.py 第05章     只渲染文件名以它开头的
"""
import pathlib, re, sys

root = pathlib.Path(__file__).resolve().parent.parent
prefix = sys.argv[1] if len(sys.argv) > 1 else ""
for tpl in sorted((root / "tools/tpl").glob(prefix + "*.md")):
    text = tpl.read_text(encoding="utf-8")

    def inject(m):
        f = root / m.group(1)
        return f.read_text(encoding="utf-8").replace("\r\n", "\n").rstrip("\n")

    out = re.sub(r"\{\{(code/[^}]+)\}\}", inject, text)
    if "{{" in out:
        sys.exit(f"{tpl.name}: 还有没替换的 {{{{")
    (root / "docs" / tpl.name).write_text(out, encoding="utf-8")
    print("docs/" + tpl.name, len(out.splitlines()), "行")
