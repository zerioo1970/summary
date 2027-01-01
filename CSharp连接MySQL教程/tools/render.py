"""把 tools/tpl/第NN章-*.md 渲染到 docs/：一行 {{code/路径}} 换成该文件的完整内容（代码块语言按扩展名）。
改正文只改模板，再运行：python3 tools/render.py 02"""
import re, sys, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
LANG = {'.cs': 'csharp', '.sql': 'sql', '.config': 'xml', '.xml': 'xml', '.aspx': 'aspnet', '.ps1': 'powershell', '.txt': 'text'}
for nn in sys.argv[1:]:
    for tpl in (root / 'tools/tpl').glob(f'第{nn}章-*.md'):
        def rep(m):
            p = root / m.group(1)
            body = p.read_text(encoding='utf-8-sig').replace('\r\n', '\n')
            return '```' + LANG.get(p.suffix, '') + '\n' + body + '```'
        out = re.sub(r'^\{\{(code/[^}]+)\}\}$', rep, tpl.read_text(encoding='utf-8'), flags=re.M)
        (root / 'docs' / tpl.name).write_text(out, encoding='utf-8')
        print('渲染', tpl.name)
