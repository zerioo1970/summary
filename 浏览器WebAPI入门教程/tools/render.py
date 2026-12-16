#!/usr/bin/env python3
# 用法：render.py 模板.md 输出.md
# 模板里一行 {{chNN/相对路径}} 会被替换成该文件的完整内容（放进代码块，语言按扩展名）
import re, sys, pathlib
R = pathlib.Path('/projects/sandbox/summary/浏览器WebAPI入门教程/code')
LANG = {'.html': 'html', '.js': 'js', '.css': 'css', '.cs': 'csharp', '.json': 'json'}
src = pathlib.Path(sys.argv[1]).read_text()
def rep(m):
    p = R / m.group(1)
    text = p.read_text()
    if not text.endswith('\n'):
        text += '\n'
    return '```' + LANG.get(p.suffix, '') + '\n' + text + '```'
out = re.sub(r'^\{\{(ch\d+/[^}]+)\}\}$', rep, src, flags=re.M)
pathlib.Path(sys.argv[2]).write_text(out)
print('rendered', sys.argv[2])
