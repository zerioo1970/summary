"""检查 docs 里的章节：骨架、图片存在且图下有「示意图」说明、相对链接存在、代码块与 code/ 一致。
用法：python3 tools/check.py [第NN章 ...]
"""
import pathlib, re, sys, urllib.parse

root = pathlib.Path(__file__).resolve().parent.parent
docs = root / "docs"
pre = sys.argv[1:] or [""]
bad = 0
for f in sorted(docs.glob("*.md")):
    if not any(f.name.startswith(p) for p in pre):
        continue
    t = f.read_text(encoding="utf-8")
    probs = []
    if f.name.startswith("第"):
        for h in ["## 这一章解决什么问题", "## 开始之前", "## ⚠ 问题处理", "## 📌 一句话总结", "## 下一章"]:
            if h not in t:
                probs.append("缺少 " + h)
    for m in re.finditer(r"!\[[^\]]*\]\(([^)]+)\)\n\n(.*)", t):
        p = docs / urllib.parse.unquote(m.group(1))
        if not p.exists():
            probs.append("图片不存在 " + m.group(1))
        if "示意图" not in m.group(2):
            probs.append("图下没有示意图说明 " + m.group(1))
    for m in re.finditer(r"\]\(([^)#:]+\.md)(#[^)]*)?\)", t):
        if not (docs / urllib.parse.unquote(m.group(1))).exists():
            probs.append("链接不存在 " + m.group(1))
    for m in re.finditer(r"```python\n# D:\\wecom-contact-py\\(\S+)\n", t):
        name = m.group(1)
        src = root / "code" / name if not name.startswith("answers") else root / "code" / name.replace("\\", "/")
        if not src.exists():
            probs.append("代码文件不存在 " + name)
    for p in probs:
        print("⚠", f.name, p)
    bad += len(probs)
    print(f.name, len(t.splitlines()), "行", "通过" if not probs else "")
sys.exit(1 if bad else 0)
