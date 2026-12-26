#!/usr/bin/env python3
# 第 41 章示意图：让电脑上的某个文件夹不再进 OneDrive
from mk_odset import write, explorer, n as tn

write('ch41-01-哪些文件夹在OneDrive里', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:360px">文件夹</th><th style="width:120px">进 OneDrive 吗</th><th>说明</th></tr>
<tr><td>C:\\Users\\zhangsan\\OneDrive - 示例科技 里的所有东西</td><td><span class="ic i-check"></span> 进</td><td>这就是同步文件夹</td></tr>
<tr><td>桌面、文档、图片</td><td><b>看备份</b></td><td>打开了备份（第 19 章）就在 OneDrive 里；地址栏是 …\\OneDrive - 示例科技\\桌面 就是</td></tr>
<tr><td>下载（Downloads）、音乐、视频</td><td><span class="ic i-x"></span> 不进</td><td>一般不在备份范围（公司另有设置的除外）</td></tr>
<tr><td>D:\\本地资料、E:\\ 等其他盘</td><td><span class="ic i-x"></span> 不进</td><td>OneDrive 文件夹以外的地方都不同步</td></tr>
</table><div class="note" style="width:860px;margin-top:10px">最简单的判断：打开那个文件夹，看「状态」列有没有云朵、绿色勾。有就在 OneDrive 里，没有就不在。</div>''', ui=False)

tree = tn('此电脑', 'i-pc', 0) + tn('本地磁盘 (D:)', lv=1) + tn('本地资料', lv=2, cls='on')
rows = '''<tr><td><span class="ic i-folder"></span> 软件安装包</td><td>2026/11/02 9:10</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 私人照片</td><td>2026/10/15 20:30</td><td>文件夹</td></tr>
<tr><td><span class="ic i-folder"></span> 旧项目资料</td><td>2026/12/26 10:05</td><td>文件夹</td></tr>'''
write('ch41-02-放不上云的东西', explorer('本地资料', '› 此电脑 › 本地磁盘 (D:) › 本地资料', tree, rows, status='3 个项目', head='<tr><th>名称</th><th>修改日期</th><th>类型</th></tr>'),
      note='在 D 盘建一个「本地资料」文件夹，专门放不需要上云的东西。这里没有「状态」列，不会同步。')

write('ch41-03-OneDrive本来就不同步的文件', '''<table class="grid" style="width:860px;background:#fff">
<tr><th style="width:280px">文件</th><th>为什么不同步</th></tr>
<tr><td>Office 打开文件时产生的临时文件，名字以 <b>~$</b> 开头</td><td>只是打开期间的临时标记，关闭文件后自动消失</td></tr>
<tr><td>desktop.ini、thumbs.db 等系统文件</td><td>Windows 自己用的，不需要同步</td></tr>
<tr><td>名字是 CON、PRN、AUX、NUL、COM1、LPT1 等的文件</td><td>Windows 的保留名字，不能用作文件名（第 44 章）</td></tr>
<tr><td>名字里有 <b>" * : &lt; &gt; ? / \\ |</b> 的文件</td><td>不允许的字符，会显示红叉（第 44 章）</td></tr>
<tr><td>公司规定不允许同步的文件类型</td><td>IT 可以设置，例如 Outlook 的 .pst 数据文件</td></tr>
</table>''', ui=False)
