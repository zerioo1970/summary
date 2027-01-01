#!/usr/bin/env python3
"""把 tools/tpl/同名模板中的 {{code:相对 code/ 的路径}} 渲染到 docs/。"""
from pathlib import Path
import re,sys
root=Path(__file__).resolve().parents[1]
name=sys.argv[1]
src=root/'tools'/'tpl'/(name+'.md'); out=root/'docs'/(name+'.md')
if not src.exists(): raise SystemExit('模板不存在：'+str(src))
languages={'.sql':'sql','.ps1':'powershell','.bat':'bat','.cmd':'bat','.txt':'text','.sh':'bash'}
def put(m):
 p=root/'code'/m.group(1)
 if not p.exists(): raise SystemExit('代码不存在：'+str(p))
 lang=languages.get(p.suffix,'text')
 return f'```{lang}\n{p.read_text(encoding="utf-8").rstrip()}\n```'
text=re.sub(r'\{\{code:([^}]+)\}\}',put,src.read_text(encoding='utf-8'))
out.write_text(text,encoding='utf-8')
print('rendered',out)
