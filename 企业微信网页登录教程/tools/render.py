#!/usr/bin/env python3
"""用法：python3 tools/render.py 第03章-HTML和fetch显示员工信息
模板 tools/tpl/<名>.md 里整行写 {{code/路径}}，渲染时换成该文件全文（不含代码围栏，围栏写在模板里）。
渲染结果写到 docs/<名>.md，并检查：占位符都替换了、引用的图片都存在。"""
import re, sys, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for name in sys.argv[1:]:
    s = open(f'{R}/tools/tpl/{name}.md', encoding='utf-8').read()
    def rep(m):
        p = m.group(1)
        t = open(f'{R}/{p}', encoding='utf-8').read()
        return t[:-1] if t.endswith('\n') else t
    out = re.sub(r'^\{\{(code/[^}]+)\}\}$', rep, s, flags=re.M)
    left = re.findall(r'\{\{code/[^}]+\}\}', out)
    imgs = [i for i in re.findall(r'!\[[^\]]*\]\(([^)]+)\)', out) if not os.path.exists(f'{R}/docs/{i}')]
    open(f'{R}/docs/{name}.md', 'w', encoding='utf-8').write(out)
    print(name, '行数', out.count('\n'), '未替换', left, '缺图', imgs)
