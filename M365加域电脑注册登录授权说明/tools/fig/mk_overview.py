# 生成第 2 章的「完整流程总图」：python3 mk_overview.py，然后 bash ../shot.sh ch02-02
# 画法：六条竖线是六方（和第 1 章编号一致），每一行是一步，箭头从发起方指向被连接方。
# 实线箭头 = 发起连接；虚线箭头 = 对方返回的结果（云端不会主动连进公司）；方框 = 在本机内部完成。
import html

LANES = ['① 域控制器<br/>DC01', '② 同步服务器<br/>SYNC01', '③ 员工电脑<br/>ZHANGSAN-PC',
         '④ 世纪互联版<br/>Entra ID', '⑤ Office<br/>许可证服务', '⑥ Intune<br/>（公司启用时）']
W = 186          # 每条泳道宽度（像素）
NUMW = 58        # 左侧步骤编号列宽

# 每个环节：(标题, 何时发生, 章节, 颜色, [步骤])
# 步骤：('m', 从, 到, 文字)   发起连接
#       ('r', 从, 到, 文字)   返回结果
#       ('s', 泳道, 文字)      本机内部
#       ('x', 文字)            旁注（整行）
STAGES = [
 ('环节一　账号同步', 'IT 建好或修改账号后，每 30 分钟', '第 5 章　2.1 节第 2 项', '#6b6b6b', [
   ('m', 2, 1, '读取张三的账号、ZHANGSAN-PC 的计算机对象'),
   ('m', 2, 4, '写入云端：同一个张三、同一台电脑'),
   ('x', '使用密码哈希同步时，密码的哈希也同步上云（约每 2 分钟）；使用 AD FS 联合时不同步密码'),
 ]),
 ('环节二　设备混合加入', '电脑加域后第一次开机、登录时；成功一次后不再做', '第 6 章　2.1 节第 5 项', '#ca5010', [
   ('m', 3, 1, '读取 SCP：公司的租户 ID 和域名'),
   ('s', 3, '本机生成设备密钥对，私钥由 TPM 保护'),
   ('m', 3, 1, '把设备公钥写进自己的计算机对象（userCertificate）'),
   ('m', 2, 4, '把带公钥的计算机对象同步上云（云端记录显示「待定」）'),
   ('m', 3, 4, '系统账户连设备注册服务：云端核对公钥，完成注册'),
   ('r', 4, 3, '发回设备证书，电脑成为「混合加入」设备'),
   ('x', '使用 AD FS 联合时：电脑用 AD FS 给的令牌直接注册，不用等上面的同步'),
 ]),
 ('环节三　登录 Windows，拿到 PRT', '每次用域账号登录 Windows；之后约每 4 小时续订', '第 7 章　2.1 节第 4、6 项', '#0f6cbd', [
   ('m', 3, 1, 'Kerberos：核对域账号密码，拿到票据（访问公司共享、打印机）'),
   ('m', 3, 4, 'CloudAP 发送：账号密码 + 用设备私钥签名的证明'),
   ('r', 4, 3, '发回 PRT 和会话密钥，会话密钥由 TPM 保护'),
   ('x', '使用 AD FS 联合时：CloudAP 先到公司 AD FS 核对密码、换回令牌，再交给 Entra ID'),
 ]),
 ('环节四　应用自动登录', '打开 Outlook、Teams、OneDrive、Edge 时', '第 8 章　2.1 节第 6 项', '#5b5fc7', [
   ('s', 3, '应用向 WAM 要令牌'),
   ('m', 3, 4, 'WAM 出示 PRT，用会话密钥签名'),
   ('r', 4, 3, '发回访问令牌和刷新令牌；应用只拿到访问令牌'),
   ('x', 'Edge 打开网页时：浏览器向 Windows 要一个 PRT Cookie 附在登录请求里，作用相同'),
 ]),
 ('环节五　许可证授权', '第一次打开 Word 时；之后定期续订', '第 9 章　2.1 节第 2 项', '#107c10', [
   ('s', 3, 'Word 先按环节四拿到访问令牌'),
   ('m', 3, 5, '带令牌查询：张三有没有「Microsoft 365 企业应用版」'),
   ('r', 5, 3, '发回许可证令牌，保存在本机，Office 显示已激活'),
   ('x', '许可证令牌存在 %localappdata%\\Microsoft\\Office\\Licenses，定期联网续订；长时间续订不上，Office 进入功能受限模式（第 20 章）'),
 ]),
 ('环节六　Intune 设备管理', '组策略下发后，用户登录时；之后后台定期签入', '第 10 章　2.1 节第 7 项', '#8764b8', [
   ('m', 3, 1, '刷新组策略：拿到「自动 MDM 注册」，创建注册计划任务'),
   ('m', 3, 6, '用登录用户的身份（环节三的 PRT）注册到 Intune'),
   ('m', 3, 6, '之后定期签入：领取策略和应用，报告合规状态'),
 ]),
]

def cx(lane):  # 泳道中心的横坐标（相对行左边）
    return NUMW + (lane - 0.5) * W

rows = []
step_no = 0
for si, (title, when, ch, color, steps) in enumerate(STAGES, 1):
    rows.append(f'<div class="qstage" style="border-color:{color};color:{color}"><b>{title}</b>'
                f'<span class="qwhen">{when}</span><span class="qch">{ch}</span></div>')
    k = 0
    for st in steps:
        if st[0] == 'x':
            rows.append(f'<div class="qrow"><div class="qnum"></div><div class="qaside">{html.escape(st[1])}</div></div>')
            continue
        k += 1
        num = f'{si}-{k}'
        if st[0] == 's':
            lane, text = st[1], st[2]
            left = cx(lane) - 120
            rows.append(f'<div class="qrow"><div class="qnum" style="background:{color}">{num}</div>'
                        f'<div class="qself" style="left:{left}px;border-color:{color}">{html.escape(text)}</div></div>')
            continue
        kind, a, b, text = st
        x1, x2 = sorted((cx(a), cx(b)))
        right = b > a
        cls = 'qmsg' + (' qret' if kind == 'r' else '')
        head = 'qhead-r' if right else 'qhead-l'
        # 文字放在箭头上方；箭头太短时文字向两边放宽
        tl = min(x1, x2) ; tw = min(max(x2 - x1, len(text) * 13 + 24), 6 * W - 8)
        tleft = (x1 + x2) / 2 - tw / 2
        tleft = max(NUMW + 4, min(tleft, NUMW + 6 * W - tw - 4))
        rows.append(f'<div class="qrow"><div class="qnum" style="background:{color}">{num}</div>'
                    f'<div class="qtxt" style="left:{tleft}px;width:{tw}px">{html.escape(text)}</div>'
                    f'<div class="{cls} {head}" style="left:{x1}px;width:{x2 - x1}px;color:{color}"></div></div>')

lane_heads = ''.join(f'<div class="qlh">{t}</div>' for t in LANES)
groups = (f'<div class="qgrp" style="width:{2*W - 8}px">公司机房</div>'
          f'<div class="qgrp" style="width:{W - 8}px">你的桌上</div>'
          f'<div class="qgrp qcloud" style="width:{3*W - 8}px">云端（主要是世纪互联云）</div>')
lines = ''.join(f'<div class="qlife" style="left:{cx(i)}px"></div>' for i in range(1, 7))

css = f"""
.qov {{ width:{NUMW + 6*W}px; position:relative; font-size:13px; }}
.qgrps {{ display:flex; gap:8px; margin-left:{NUMW}px; margin-bottom:6px; }}
.qgrp {{ text-align:center; font-weight:bold; color:#555; border-bottom:2px solid #bbb; padding-bottom:2px; }}
.qgrp.qcloud {{ color:#0f6cbd; border-color:#0f6cbd; }}
.qheads {{ display:flex; margin-left:{NUMW}px; position:relative; z-index:2; }}
.qlh {{ width:{W}px; padding:0 6px; }}
.qlh {{ text-align:center; font-weight:bold; line-height:1.35; }}
.qlh {{ background:#fff; }}
.qlh::before {{ content:none; }}
.qheadbox {{ display:flex; margin-left:{NUMW}px; }}
.qbody {{ position:relative; padding-bottom:8px; }}
.qlife {{ position:absolute; top:0; bottom:0; width:0; border-left:2px dashed #c8c8c8; }}
.qstage {{ position:relative; z-index:2; margin:12px 0 4px; border-left:6px solid; background:#fafafa; padding:5px 10px; display:flex; gap:16px; align-items:baseline; }}
.qstage b {{ font-size:15px; }}
.qstage .qwhen {{ color:#555; font-size:12.5px; flex:1; }}
.qstage .qch {{ color:#555; font-size:12.5px; }}
.qrow {{ position:relative; height:44px; z-index:2; }}
.qnum {{ position:absolute; left:6px; top:10px; width:40px; height:22px; border-radius:11px; color:#fff; font-size:12px; font-weight:bold; text-align:center; line-height:22px; }}
.qtxt {{ position:absolute; top:2px; text-align:center; line-height:1.25; font-size:12.5px; background:rgba(255,255,255,.85); }}
.qmsg {{ position:absolute; top:33px; height:0; border-top:2px solid currentColor; }}
.qmsg.qret {{ border-top-style:dashed; }}
.qmsg::after {{ content:''; position:absolute; top:-7px; border:6px solid transparent; }}
.qhead-r::after {{ right:-2px; border-left:10px solid currentColor; border-right:0; }}
.qhead-l::after {{ left:-2px; border-right:10px solid currentColor; border-left:0; }}
.qself {{ position:absolute; top:7px; width:240px; padding:4px 8px; border:2px solid; border-radius:6px; background:#fff; text-align:center; font-size:12.5px; line-height:1.3; }}
.qaside {{ position:absolute; left:{NUMW}px; right:0; top:8px; text-align:center; font-size:12.5px; color:#444; background:#fff4ce; border:1px solid #e3b400; border-radius:4px; padding:3px 8px; }}
.qkey {{ display:flex; gap:28px; margin-top:10px; font-size:12.5px; color:#333; align-items:center; flex-wrap:wrap; }}
.qkey i {{ display:inline-block; width:46px; height:0; border-top:2px solid #333; vertical-align:middle; margin-right:6px; }}
.qkey i.d {{ border-top-style:dashed; }}
.qkey s {{ display:inline-block; width:30px; height:16px; border:2px solid #333; border-radius:4px; vertical-align:middle; margin-right:6px; text-decoration:none; }}
"""

page = f"""<!DOCTYPE html><html lang="zh-CN"><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"><style>{css}</style></head>
<body><div id="fig"><div class="qov">
<div class="qgrps">{groups}</div>
<div class="qheads">{lane_heads}</div>
<div class="qbody">{lines}
{''.join(rows)}
</div>
<div class="qkey"><span><i></i>实线箭头：发起连接（从箭头尾部一方主动连过去）</span><span><i class="d"></i>虚线箭头：对方返回的结果</span><span><s></s>方框：在电脑内部完成</span></div>
<div class="legend" style="max-width:none;margin-top:8px">和云端之间的连接全部由公司这边发起，主要走 HTTPS 443；云端不会主动连进公司网络。左侧编号「2-5」表示环节二的第 5 步；环节和第 2 章各节一致，每个环节右侧标了详见哪一章，以及对应 2.1 节那张条件图的第几项。</div>
</div></div></body></html>"""
open('src/ch02-02-完整流程总图.html', 'w').write(page)
print('已生成 src/ch02-02-完整流程总图.html')
