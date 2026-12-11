# term.py out.html title < text  : render terminal text as an image-ready html
import sys,html
out,title=sys.argv[1],sys.argv[2]
txt=sys.stdin.read().rstrip('\n')
open(out,'w').write(f'''<html><head><link rel=stylesheet href="file:///projects/sandbox/.tools/fig/common.css"><style>
#fig{{background:#1e1e1e;padding:0;border-radius:6px;overflow:hidden}}
.bar{{background:#3a3a3a;color:#ddd;font-size:13px;padding:6px 12px}}
pre{{margin:0;padding:12px 16px;font-family:M,SC;font-size:14px;line-height:1.35;color:#e6e6e6}}
</style></head><body><div id=fig><div class=bar>{html.escape(title)}</div><pre>{html.escape(txt)}</pre></div></body></html>''')
