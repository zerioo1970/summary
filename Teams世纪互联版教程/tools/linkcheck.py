#!/usr/bin/env python3
"""检查正文里的外部链接：python3 tools/linkcheck.py 第NN章
打印每个链接的网页标题。标题是通用首页（例如「Microsoft 365 帮助和学习」「Microsoft Learn」）
或打不开的，说明链接是错的，必须换成真实存在的页面。"""
import os, re, sys, html, urllib.request
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
BAD = ['帮助和学习', 'Microsoft Support</title', 'Page not found', '找不到', '404']
bad = 0
for fn in sorted(os.listdir(DOCS)):
    if not fn.endswith('.md') or (sys.argv[1:] and not any(fn.startswith(a) for a in sys.argv[1:])):
        continue
    for u in sorted(set(re.findall(r'\]\((https?://[^)\s]+)\)', open(os.path.join(DOCS, fn), encoding='utf-8').read()))):
        try:
            req = urllib.request.Request(u, headers={'User-Agent': 'Mozilla/5.0', 'Accept-Language': 'zh-CN'})
            body = urllib.request.urlopen(req, timeout=20).read(300000).decode('utf-8', 'ignore')
            m = re.search(r'<title>([^<]*)', body)
            t = html.unescape(m.group(1)).strip() if m else '(无标题)'
        except Exception as e:
            t = 'ERROR ' + str(e)
        ok = not (t.startswith('ERROR') or t.startswith('Microsoft 365 帮助和学习') or t in ('Microsoft Learn', '(无标题)') or 'not found' in t.lower() or '找不到' in t)
        if not ok: bad += 1
        print(('✓ ' if ok else '✗ ') + fn[:5] + ' ' + t[:70] + '  ' + u)
print('错误链接数：', bad)
sys.exit(1 if bad else 0)
