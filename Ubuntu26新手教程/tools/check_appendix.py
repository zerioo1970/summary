"""检查附录结构、图片、图注、代码块和本地链接。用法：python3 tools/check_appendix.py A"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SPECS = {
    "A": ("附录A-命令速查表.md", ["## 使用方法", "## Shell 与帮助", "## 文件与目录", "## 网络", "## 常见陷阱"]),
    "B": ("附录B-常见报错和处理方法.md", ["## 使用方法", "## 现象索引", "## Shell、路径和脚本", "## 网络和服务", "## 常见陷阱"]),
    "C": ("附录C-常用配置文件一览.md", ["## 使用方法", "## 修改配置的安全步骤", "## Shell 与用户环境", "## 网络", "## 常见陷阱"]),
}

if len(sys.argv) != 2 or sys.argv[1].upper() not in SPECS:
    print("用法：python3 tools/check_appendix.py A|B|C")
    raise SystemExit(2)

key = sys.argv[1].upper()
name, required = SPECS[key]
path = ROOT / "docs" / name
errors: list[str] = []
if not path.is_file():
    print(f"文件不存在：{path}")
    raise SystemExit(1)
text = path.read_text(encoding="utf-8")

for heading in required:
    if heading not in text:
        errors.append(f"缺少必要小节：{heading}")
if "```mermaid" in text.lower():
    errors.append("正文不能内嵌 Mermaid")
if text.count("```") % 2:
    errors.append("代码块 ``` 不成对")

images = re.findall(r"!\[[^\]]*\]\(([^)]+)\)", text)
if not 4 <= len(images) <= 6:
    errors.append(f"应有 4–6 张图，实际 {len(images)} 张")
for image in images:
    target = path.parent / image
    if not target.is_file():
        errors.append(f"图片不存在：{image}")
    pattern = re.escape(f"]({image})") + r"\n\n\*图[^\n]+\*"
    if not re.search(pattern, text):
        errors.append(f"图片后缺少图注：{image}")

# 检查 Markdown 本地链接；跳过网页、页内锚点和图片（图片已单独检查）。
image_set = set(images)
for raw in re.findall(r"(?<!!)\[[^\]]+\]\(([^)]+)\)", text):
    link = raw.split("#", 1)[0]
    if not link or link.startswith(("http://", "https://", "mailto:")) or raw.startswith("#"):
        continue
    if raw in image_set:
        continue
    if not (path.parent / link).exists():
        errors.append(f"本地链接不存在：{raw}")

print(f"{name}：{len(text.splitlines())} 行，{len(images)} 张图")
if errors:
    print("\n".join(errors))
    raise SystemExit(1)
print("检查通过")
