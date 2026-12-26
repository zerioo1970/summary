#!/usr/bin/env python3
# 第 40 章示意图：暂停同步和断开这台电脑
from mk_odset import write, explorer, n as tn

write('ch40-01-三种停下来的方式', '''<table class="grid" style="width:880px;background:#fff">
<tr><th style="width:150px"></th><th>暂停同步</th><th>退出 OneDrive</th><th>取消链接此电脑</th></tr>
<tr><td><b>怎么做</b></td><td>云朵 → 齿轮 → 暂停同步</td><td>云朵 → 齿轮 → 退出 OneDrive</td><td>设置 → 帐户 → 取消链接此电脑</td></tr>
<tr><td><b>多久</b></td><td>2、8、24 小时，到时间自动恢复</td><td>到下次开机或手动打开</td><td>一直，直到你重新登录</td></tr>
<tr><td><b>电脑上的文件</b></td><td>都在，照常能用</td><td>都在，照常能用</td><td>已下载的留下；<b>仅联机的消失</b></td></tr>
<tr><td><b>这台电脑还登录着账号吗</b></td><td>是</td><td>是</td><td><b>否</b></td></tr>
<tr><td><b>云上的文件</b></td><td>不受影响</td><td>不受影响</td><td>不受影响</td></tr>
<tr><td><b>适合</b></td><td>开会、网络紧张，临时停一下</td><td>很少需要</td><td>不再用这台电脑办公；换电脑；送修；搬 OneDrive 文件夹</td></tr>
</table>''', ui=False)

tree = tn('OneDrive - 示例科技', 'i-folder', 0, 'on') + tn('报价', lv=1) + tn('周报', lv=1) + tn('此电脑', 'i-pc')
rows = '''<tr><th>名称</th><th class="hl">状态</th><th>修改日期</th><th>类型</th></tr>
<tr><td><span class="ic i-folder"></span> 报价</td><td></td><td>2026/12/20 9:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 周报</td><td></td><td>2026/12/19 17:05</td><td>文件夹</td></tr>
<tr><td><span class="ic i-excel"></span> 2026年客户名单.xlsx</td><td></td><td>2026/12/22 10:12</td><td>Excel 工作表</td></tr>
<tr><td><span class="ic i-pdf"></span> 合同模板.pdf</td><td></td><td>2026/12/10 11:02</td><td>PDF 文件</td></tr>'''
write('ch40-02-取消链接后的文件夹', explorer('OneDrive - 示例科技', '› 张三 › OneDrive - 示例科技', tree, '', status='4 个项目', head=rows),
      note='取消链接后：左侧的「OneDrive - 示例科技」变成普通文件夹图标，没有蓝色云朵；「状态」列（红框）是空的。以前是蓝色云朵（仅联机）的文件，例如「产品介绍.docx」，已经不在这里了，它们在云上。')
