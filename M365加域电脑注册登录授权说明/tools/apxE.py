#!/usr/bin/env python3
"""按各章「参考资料」和正文里的外链，重新生成 docs/附录E-参考资料.md：python3 tools/apxE.py"""
import os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = os.path.join(ROOT, 'docs')
GROUPS = [
    ('E.1 世纪互联版服务说明和地址', ['servicedescriptions', 'urls-and-ip-address-ranges', 'set-up-your-organization']),
    ('E.2 账号同步', ['hybrid/connect']),
    ('E.3 设备注册和 PRT', ['identity/devices']),
    ('E.4 应用登录、Office 授权', ['deployedge', 'microsoft-365-apps', 'office/troubleshoot', 'troubleshoot/microsoft-365-apps', 'conditional-access', 'reference-error-codes']),
    ('E.5 Intune', ['intune', 'client-management']),
    ('E.6 Microsoft Graph PowerShell', ['microsoftgraph', 'graph/api', 'quickstart-register-app']),
]
links = {}   # url -> (title, set(keys))
for fn in sorted(os.listdir(DOCS)):
    if not fn.endswith('.md') or fn.startswith('附录E'):
        continue
    key = fn.split('-')[0]
    for title, url in re.findall(r'\[([^\]]+)\]\((https?://[^)\s]+)\)', open(os.path.join(DOCS, fn), encoding='utf-8').read()):
        if 'github.com' in url:
            continue
        links.setdefault(url, [title, set()])[1].add(key)

def fmt(keys):
    ch = sorted(int(k[1:3]) for k in keys if k.startswith('第') and k[1:3].isdigit())
    guide = any(k == '第三部分导读' for k in keys)
    ap = sorted(k[2] for k in keys if k.startswith('附录'))
    parts = []
    if ch: parts.append('第 ' + '、'.join(str(c) for c in ch) + ' 章')
    if guide: parts.append('第三部分导读')
    if ap: parts.append('附录 ' + '、'.join(ap))
    return '，'.join(parts)

out = ['# 附录E　参考资料', '', '## 这个附录有什么用', '',
       '按主题列出本说明依据的微软官方文档，都在 2026-12 打开核对过。世纪互联版的 Entra 文档优先用 docs.azure.cn（中国区文档，地址和示例都是世纪互联版的）；Microsoft 365、Intune、Office、Graph 的文档在 learn.microsoft.com。「用在」一列由 `tools/apxE.py` 按各章实际引用自动生成。', '']
used = set()
for name, pats in GROUPS:
    rows = [(u, v) for u, v in links.items() if u not in used and any(p in u for p in pats)]
    if not rows:
        continue
    out += ['## ' + name, '', '| 文档 | 用在 |', '|---|---|']
    for u, (title, keys) in sorted(rows, key=lambda x: x[1][0]):
        out.append(f'| [{title}]({u}) | {fmt(keys)} |'); used.add(u)
    out.append('')
rest = [(u, v) for u, v in links.items() if u not in used]
if rest:
    out += ['## E.7 其他', '', '| 文档 | 用在 |', '|---|---|']
    for u, (title, keys) in sorted(rest, key=lambda x: x[1][0]):
        out.append(f'| [{title}]({u}) | {fmt(keys)} |')
    out.append('')
out += ['## 参考资料', '', '本附录本身就是参考资料清单，见上面各表。', '']
open(os.path.join(DOCS, '附录E-参考资料.md'), 'w', encoding='utf-8').write('\n'.join(out))
print('附录E 已生成，共', len(links), '个链接')
