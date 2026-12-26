# 第08章（新手版）配图。nb08-01、nb08-02 是完整版 ch05-03、ch06-06 的改版：图里的章节号换成本书的。
import os, re
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'src')
HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'

def save(name, html):
    open(os.path.join(SRC, name + '.html'), 'w', encoding='utf-8').write(html)

def from_old(old, new, old_note, new_note):
    s = open(os.path.join(SRC, old + '.html'), encoding='utf-8').read()
    assert old_note in s, old
    save(new, s.replace(old_note, new_note))

# 01 上传菜单（原图说明里的"5.3 节"是完整版的节号）
from_old('ch05-03-上传菜单', 'nb08-01-上传菜单',
         '把整个文件夹连同里面的子文件夹一起上传（5.3 节）。',
         '把整个文件夹连同里面的子文件夹一起上传。')

# 02 删除确认（原图说明里的"第 9 章"是完整版的章号）
from_old('ch06-06-删除确认', 'nb08-02-删除确认',
         '删掉的文件进入回收站（第 9 章），电脑上同步的那一份也会跟着消失。',
         '删掉的文件进入网页版回收站，电脑上同步的那一份也会跟着消失。')

# 03 Windows 11 解压缩窗口
chk = '<span style="display:inline-flex;width:16px;height:16px;border-radius:3px;background:#0067b8;color:#fff;font-size:11px;align-items:center;justify-content:center;margin-right:8px">√</span>'
body = f'''<div class="win" style="width:640px">
  <div class="tb"><div class="t"><span class="ic i-zip"></span>提取压缩(Zipped)文件夹</div><div class="ctl"><span>×</span></div></div>
  <div class="body" style="padding:20px 28px 18px;font-size:14px;line-height:1.8">
    <div style="font-size:17px;color:#1a4c8c;margin-bottom:14px">选择一个目标并提取文件</div>
    <div>文件将被提取到这个文件夹(F):</div>
    <div style="display:flex;gap:10px;align-items:center;margin:6px 0 14px">
      <div class="hl-b" style="flex:1;border:1px solid #8a8a8a;padding:4px 8px;font-size:13px;background:#fff">C:\\Users\\zhangsan\\Downloads\\OneDrive_1_2026-12-22</div>
      <span class="btn">浏览(R)...</span>
    </div>
    <div style="display:flex;align-items:center">{chk}完成时显示提取的文件(H)</div>
    <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:26px">
      <span class="btn p hl" style="padding:5px 26px">提取(E)</span><span class="btn" style="padding:5px 26px">取消</span>
    </div>
  </div>
</div>
<div class="note" style="margin-top:10px;width:0;min-width:100%">蓝色虚线框：解压出来的文件放在哪里，默认是压缩包旁边一个同名文件夹，一般不用改。红框：点「提取」。按钮文字以你电脑上的为准。</div>'''
save('nb08-03-解压缩窗口', HEAD + '<div class="fig ui">\n' + body + '\n</div></body></html>\n')

# 04 两种"收藏夹"
cards = '''<style>.fig{width:min-content}.two{display:grid;grid-template-columns:repeat(2,400px);gap:14px}
.two .card div{font-size:13px;line-height:1.9}.two .card h5{font-size:16px;margin-bottom:8px}</style>
<div class="two">
<div class="card blue"><h5><span class="ic i-od-blue"></span> OneDrive 网页左侧的「收藏夹」</h5>
<div>· 在哪里：OneDrive 网页<b>左侧导航</b>里，「共享」下面（位置以你看到的为准）</div>
<div>· 收藏的是：<b>文件、文件夹</b></div>
<div>· 怎么加：文件上右键 → 添加到收藏夹（8.10 节）</div>
<div>· 换电脑、换浏览器：登录工作账号后还在</div>
<div>· 取消收藏：文件不会被删除</div></div>
<div class="card gray"><h5>☆ Edge 浏览器的收藏夹</h5>
<div>· 在哪里：浏览器<b>地址栏下面</b>的收藏夹栏，或按 Ctrl + Shift + O</div>
<div>· 收藏的是：<b>网址</b>，例如「我的 OneDrive」</div>
<div>· 怎么加：地址栏右边的 ☆，或按 Ctrl + D（第 2 章）</div>
<div>· 换电脑、换浏览器：不一定跟过去</div>
<div>· 删除收藏：网页本身不受影响</div></div>
</div>'''
save('nb08-04-两种收藏夹', HEAD + '<div class="fig">\n' + cards + '\n</div></body></html>\n')
print('ok')
