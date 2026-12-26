from odpage import *

CMD = '<span class="plus">+ 新建</span><span>上传</span><span>排序</span><span>视图</span>'
WURL = 'https://sample-my.sharepoint.cn/:w:/r/personal/zhangsan_sample_com_cn/...'
XURL = 'https://sample-my.sharepoint.cn/:x:/r/personal/zhangsan_sample_com_cn/...'

def app(color, name, fname, status, right, ribbon, body, url, width=900, extra=''):
    return browser(url, fname, f'''<div style="position:relative">
<div style="background:{color};color:#fff;height:44px;display:flex;align-items:center;gap:14px;padding:0 14px">
 <span style="width:18px;height:18px;background-image:radial-gradient(#fff 1.6px, transparent 1.8px);background-size:6px 6px"></span>
 <b style="font-size:16px">{name}</b>{status}<div style="flex:1"></div>{right}</div>
<div style="display:flex;gap:20px;padding:8px 16px;border-bottom:1px solid #ddd;font-size:13px;align-items:center">{ribbon}</div>
{body}{extra}</div>''', width=width)

RIB_W = '<span>文件</span><b style="border-bottom:2px solid #185abd">开始</b><span>插入</span><span>布局</span><span>引用</span><span>审阅</span><span>视图</span>'
DOC = '''<div style="background:#f3f3f3;height:290px;display:flex;justify-content:center;padding-top:18px;overflow:hidden">
 <div style="width:460px;background:#fff;box-shadow:0 1px 4px rgba(0,0,0,.2);padding:34px 46px;font-size:13px;line-height:1.9">
 <div style="font-size:20px;font-weight:700;margin-bottom:8px">产品介绍</div>
 <div>示例科技成立于 2010 年，主要产品包括……</div><div>一、产品特点</div><div style="color:#999">……</div></div></div>'''

# 01 点文件名打开
write('ch07-01-点文件名打开', od(CMD, '我的文件',
    head() + rows(['报价', '客户名单', '产品介绍', '合同模板'], cls={'产品介绍': 'hl'}).replace('产品介绍.docx</div>', '<span style="text-decoration:underline;color:#0f6cbd">产品介绍.docx</span></div>').replace('</span>产品介绍.docx', '</span>'),
    body_h=300), note='单击文件名（红框）就会在浏览器里打开。Word、Excel、PowerPoint 文件用网页版 Office 打开，在新标签页里显示。')

# 02 Word 网页版界面
write('ch07-02-Word网页版界面', app('#185abd', 'Word', '产品介绍.docx',
    '<span style="padding:2px 8px;background:#2b6fd1;border-radius:4px">产品介绍 · 已保存</span><span class="badge o">1</span>',
    '<span class="badge o">2</span><span style="background:#fff;color:#185abd;border-radius:4px;padding:2px 10px">共享</span><span>张三</span>',
    RIB_W + '<div style="flex:1"></div><span class="badge o">3</span><span style="border:1px solid #888;border-radius:4px;padding:2px 10px">编辑 ▼</span>',
    DOC, WURL),
    note='① 文件名和保存状态（7.3 节）；② 共享按钮（第 23 章）；③ 编辑模式按钮，点开可以切换模式或「在桌面应用中打开」（7.2 节）。')

# 03 编辑模式菜单
write('ch07-03-编辑模式菜单', app('#185abd', 'Word', '产品介绍.docx',
    '<span style="padding:2px 8px;background:#2b6fd1;border-radius:4px">产品介绍 · 已保存</span>',
    '<span>张三</span>',
    RIB_W + '<div style="flex:1"></div><span class="hl" style="border:1px solid #888;border-radius:4px;padding:2px 10px">编辑 ▼</span>',
    DOC, WURL,
    extra=menu(['<div><b>编辑</b><div class="small">直接修改文档</div></div>',
                '<div><b>审阅</b><div class="small">修改会显示为修订，方便别人看到改了什么</div></div>',
                '<div><b>查看</b><div class="small">只读，不会误改</div></div>', '-',
                ('<span class="ic i-word"></span><b>在桌面应用中打开</b>', 'on hl-o')],
               'right:14px;top:86px;width:300px')),
    note='橙框：用电脑上的 Word 打开这个文件，改完的内容仍然保存在 OneDrive 里。菜单里的文字以实际为准。')

# 04 Edge 打开桌面应用提示
write('ch07-04-浏览器询问打开Word', app('#185abd', 'Word', '产品介绍.docx',
    '<span style="padding:2px 8px;background:#2b6fd1;border-radius:4px">产品介绍 · 已保存</span>', '<span>张三</span>',
    RIB_W, DOC, WURL,
    extra='''<div class="dlg abs" style="left:200px;top:0px;width:440px;font-size:13px">
<h4>此站点正在尝试打开 Word。</h4>
<div>https://sample-my.sharepoint.cn 想打开此应用程序。</div>
<div style="margin-top:8px"><span style="display:inline-block;width:14px;height:14px;border:1px solid #333;vertical-align:middle"></span> 始终允许 sample-my.sharepoint.cn 在关联的应用中打开此类链接</div>
<div class="btns"><span class="btn p hl">打开</span><span class="btn">取消</span></div></div>'''),
    note='点「在桌面应用中打开」后，Edge 会先问一次，点「打开」。在自己的电脑上可以勾选「始终允许」，以后不再问。文字以实际为准。')

# 05 保存状态
def status_bar(text, cls=''):
    return f'''<div style="background:#185abd;color:#fff;height:44px;display:flex;align-items:center;gap:14px;padding:0 14px;width:520px;border-radius:6px">
<b>Word</b><span class="{cls}" style="padding:2px 8px;background:#2b6fd1;border-radius:4px">{text}</span></div>'''
write('ch07-05-保存状态', f'''<div class="col-flex">
<div style="display:flex;gap:14px;align-items:center"><span class="tag gray" style="width:80px;text-align:center">正在输入</span>{status_bar('产品介绍 · 正在保存…')}</div>
<div style="display:flex;gap:14px;align-items:center"><span class="tag g" style="width:80px;text-align:center">停下几秒</span>{status_bar('产品介绍 · 已保存', 'hl')}</div>
<div style="display:flex;gap:14px;align-items:center"><span class="tag" style="width:80px;text-align:center">断网时</span>{status_bar('产品介绍 · 未连接，无法保存', '')}</div>
</div>''', note='网页版没有「保存」按钮，看文件名旁边的状态就知道有没有存好。看到「已保存」再关标签页。状态文字以实际为准。')

# 06 多人同时编辑（Excel）
cells = ''
data = [['客户', '联系人', '报价（元）', '状态'],
        ['华东建材', '陈经理', '128,000', '已发送'],
        ['南方物流', '刘经理', '86,500', '<span style="outline:2px solid #c239b3;outline-offset:1px;position:relative">洽谈中<span class="abs" style="left:calc(100% + 14px);top:0;background:#c239b3;color:#fff;font-size:11px;padding:1px 6px;white-space:nowrap">李四</span></span>'],
        ['北方机电', '王经理', '<span style="outline:2px solid #107c41;outline-offset:1px">54,000</span>', '待报价']]
rows_h = ''.join('<tr>' + f'<td style="background:#f3f3f3;color:#666;text-align:center;width:30px">{i + 1}</td>' +
                 ''.join(f'<td style="border:1px solid #e1e1e1;padding:6px 10px;{"font-weight:700;" if i == 0 else ""}">{c}</td>' for c in r) + '</tr>'
                 for i, r in enumerate(data))
write('ch07-06-多人同时编辑', app('#107c41', 'Excel', '报价单.xlsx',
    '<span style="padding:2px 8px;background:#1d8a52;border-radius:4px">报价单 · 已保存</span>',
    '<span class="hl" style="display:flex;gap:4px;padding:2px"><span style="width:26px;height:26px;border-radius:50%;background:#c239b3;display:flex;align-items:center;justify-content:center;font-size:12px">李</span><span style="width:26px;height:26px;border-radius:50%;background:#c7e0f4;color:#0f548c;display:flex;align-items:center;justify-content:center;font-size:12px">张</span></span>',
    '<span>文件</span><b style="border-bottom:2px solid #107c41">开始</b><span>插入</span><span>公式</span><span>数据</span><span>审阅</span><span>视图</span>',
    f'<div style="padding:30px 16px 60px"><table style="border-collapse:collapse;font-size:13px">{rows_h}</table></div>', XURL),
    note='红框：右上角显示正在打开这个文件的人的头像。表格里紫色框是李四正在点的单元格，绿色框是你自己的。几秒内就能看到对方输入的内容。')

# 07 PDF 预览
write('ch07-07-PDF预览', browser('https://sample-my.sharepoint.cn/personal/zhangsan_sample_com_cn/...', '合同模板.pdf', '''
<div style="background:#1f1f1f;color:#fff;height:44px;display:flex;align-items:center;gap:16px;padding:0 14px">
<span class="hl" style="padding:0 6px">← 返回</span><span class="ic i-pdf"></span><b>合同模板.pdf</b><div style="flex:1"></div>
<span>共享</span><span class="hl-o" style="padding:0 6px">↓ 下载</span><span>打印</span><span>…</span></div>
<div style="background:#3b3b3b;height:330px;display:flex;justify-content:center;padding-top:20px;overflow:hidden">
<div style="width:300px;background:#fff;padding:30px;font-size:12px;line-height:2"><div style="text-align:center;font-weight:700;font-size:16px">销售合同</div>
<div>甲方：示例科技有限公司</div><div>乙方：____________</div><div style="color:#aaa">……</div></div></div>
<div style="background:#1f1f1f;color:#ccc;text-align:center;padding:6px;font-size:12px">第 1 页，共 3 页　－　＋</div>''', width=760),
    note='PDF、图片、视频在 OneDrive 里直接预览。红框「返回」回到文件列表，橙框「下载」保存到电脑。工具栏按钮以实际为准。')

# 08 .doc 转换
write('ch07-08-旧格式转换', app('#185abd', 'Word', '旧版报价说明.doc',
    '<span style="padding:2px 8px;background:#2b6fd1;border-radius:4px">旧版报价说明 · 兼容模式</span>', '<span>张三</span>',
    RIB_W, DOC.replace('产品介绍', '报价说明'), WURL,
    extra='''<div class="dlg abs" style="left:190px;top:40px;width:470px;font-size:13px">
<h4>转换此文档?</h4>
<div>若要编辑此文档，Word 网页版需要将它转换为新格式 (.docx)。转换会生成一份新副本，原来的 .doc 文件保留不变。</div>
<div class="btns"><span class="btn p hl">转换</span><span class="btn">取消</span></div></div>'''),
    note='点「转换」后，同一个文件夹里会多出一个同名的 .docx 文件，以后用这个新文件。对话框文字以实际为准。')
