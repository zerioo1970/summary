"""按图在正文里出现的顺序，重排一章的图片序号（PNG、HTML 源文件、Mermaid 源文件一起改名）。用法：python3 tools/renum.py 03"""
import re, sys, pathlib, subprocess

def mv(a, b):
    # 已经提交过的文件用 git mv，新文件直接改名
    if subprocess.run(['git', 'ls-files', '--error-unmatch', str(a)], cwd=root, capture_output=True).returncode == 0:
        subprocess.run(['git', 'mv', str(a), str(b)], check=True, cwd=root)
    else:
        a.rename(b)
root = pathlib.Path(__file__).resolve().parent.parent
nn = sys.argv[1]
md = next((root / 'docs').glob(f'第{nn}章-*.md'))
s = md.read_text(encoding='utf-8')
refs = re.findall(rf'\]\(images/ch{nn}-(\d\d)-([^)]+)\.png\)', s)
plan = [(old, name, f'{i:02d}') for i, (old, name) in enumerate(refs, 1) if old != f'{i:02d}']
dirs = [('docs/images', '.png'), ('tools/fig/src', '.html'), ('tools/fig/mmd', '.mmd')]
moved = []
for old, name, new in plan:
    for d, ext in dirs:
        f = root / d / f'ch{nn}-{old}-{name}{ext}'
        if f.exists():
            t = root / d / f'ch{nn}-tmp{new}-{name}{ext}'
            mv(f, t)
            moved.append((t, root / d / f'ch{nn}-{new}-{name}{ext}'))
    s = s.replace(f'images/ch{nn}-{old}-{name}.png', f'images/ch{nn}-{new}-{name}.png')
for t, n in moved:
    mv(t, n)
md.write_text(s, encoding='utf-8')
print(md.name, '改名', len(plan), '张' if plan else '（不用改）')
