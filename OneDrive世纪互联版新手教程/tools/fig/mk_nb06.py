# 第06章（新手版）配图：从完整版 ch16 的 HTML 复制样式，改成本书的章号和说明
import re, os
SRC = os.path.join(os.path.dirname(__file__), 'src')

def rd(name):
    return open(os.path.join(SRC, name), encoding='utf-8').read()

def styles(name):
    return ''.join(re.findall(r'<style>[\s\S]*?</style>', rd(name)))

HEAD = '<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body>\n'
TAIL = '</div></body></html>\n'
NOTE = '<div class="note" style="margin-top:10px;width:0;min-width:100%">{}</div>'

def write(name, cls, body):
    open(os.path.join(SRC, name + '.html'), 'w', encoding='utf-8').write(
        HEAD + f'<div class="{cls}">\n' + body + TAIL)

ST = styles('ch16-04-任务栏云朵的状态.html')
EXTRA = '''<style>
.noent{display:inline-block;width:16px;height:16px;border-radius:50%;border:2px solid #c50f1f;position:relative;box-sizing:border-box;vertical-align:middle;background:#fff}
.noent::after{content:"";position:absolute;left:1px;right:1px;top:5px;height:2px;background:#c50f1f;transform:rotate(-45deg)}
.lg .noent{width:22px;height:22px}.lg .noent::after{top:8px}
.bd .noent{width:12px;height:12px;border-width:1.5px;border-color:#fff;background:transparent}.bd .noent::after{top:3.5px;background:#fff}
.ok{color:#107c10;font-weight:600}.warn{color:#c50f1f;font-weight:600}.mid{color:#8a5a00;font-weight:600}
</style>'''

# 01 文件状态图标大全（原理图）
rows = [
    ('<span class="ic lg i-st-cloud"></span>', '蓝色云朵（空心）', '仅联机可用', '文件只在云上，电脑上只有名字，不占硬盘空间', '<span class="ok">正常</span>', '要联网；双击时自动下载（第 7 章）'),
    ('<span class="ic lg i-st-ok"></span>', '绿色空心勾', '本地可用', '打开过，已经下载到电脑上', '<span class="ok">正常</span>', '没网也能打开；很久不打开，可能被存储感知变回云朵'),
    ('<span class="ic lg i-st-pin"></span>', '绿色实心勾', '始终保留在此设备上', '你指定要一直留在电脑上', '<span class="ok">正常</span>', '没网也能打开；不会被自动变回云朵'),
    ('<span class="ic lg i-st-sync"></span>', '两个蓝色箭头', '正在同步', '正在上传或下载', '<span class="ok">正常</span>', '等它变成勾；很久不变看本章问题 2'),
    ('<span class="ic lg i-st-err"></span>', '红色圆圈白叉', '同步出错', '这个文件没能同步', '<span class="warn">要处理</span>', '点任务栏云朵看原因（6.4 节）'),
    ('<span class="ic lg i-st-share"></span>', '人形图标', '已共享', '共享给了别人', '<span class="ok">正常</span>', '和同步图标并排出现'),
    ('<span class="ic lg i-st-lock"></span>', '小锁', '不能修改或不能同步', '常见于只有查看权限的共享文件夹', '<span class="mid">看情况</span>', '只看不改：正常；要改：问主人要编辑权限'),
    ('<span class="lg"><span class="noent"></span></span>', '红圈一道斜线', '被阻止', '公司不允许同步这类文件', '<span class="warn">要处理</span>', '移出 OneDrive 或找 IT'),
    ('<span class="muted">空白</span>', '没有任何图标', '不在 OneDrive 里', '普通的本机文件，不会同步', '<span class="ok">正常</span>', '要上云就放进 OneDrive 文件夹'),
]
t = '<table class="grid" style="width:900px;background:#fff"><tr><th style="width:60px">图标</th><th style="width:120px">样子</th><th style="width:150px">叫什么</th><th>意思</th><th style="width:64px">正常吗</th><th style="width:250px">你要知道的</th></tr>'
for r in rows:
    t += f'<tr><td class="center">{r[0]}</td><td>{r[1]}</td><td><b>{r[2]}</b></td><td>{r[3]}</td><td>{r[4]}</td><td>{r[5]}</td></tr>'
t += '</table>'
write('nb06-01-文件状态图标大全', 'fig', ST + EXTRA + t)

# 02 资源管理器里的状态列（界面示意图）
s = rd('ch16-03-资源管理器里的状态列.html')
s = re.sub(r'<div class="note"[^>]*>.*?</div>',
           NOTE.format('橙框是「状态」列。① 仅联机可用 ② 本地可用 ③ 始终保留在此设备上 ④ 正在同步 ⑤ 同步出错 ⑥ 已共享，和同步图标并排显示。'), s)
open(os.path.join(SRC, 'nb06-02-资源管理器里的状态列.html'), 'w', encoding='utf-8').write(s)

# 03 任务栏云朵的状态（原理图）
def cloud(kind='blue', bd=''):
    return f'<span class="tc"><span class="ic i-od-{kind}"></span>{bd}</span>'
crow = [
    (cloud(), '蓝色云朵', '工作账号，一切正常', '不用管'),
    (cloud('white'), '白色云朵', '个人账号（个人版）', '工作电脑上按第 4 章处理'),
    (cloud(bd='<span class="bd b" style="font-size:9px">↓</span>'), '云朵 + 转动的箭头', '正在同步', '等它结束'),
    (cloud(bd='<span class="bd k">II</span>'), '云朵 + 暂停符号', '同步已暂停，新改的文件不上传', '点开云朵 → 继续同步'),
    (cloud(bd='<span class="bd r">×</span>'), '云朵 + 红色圆圈白叉', '有文件同步失败', '点开看是哪个文件（6.4 节）'),
    (cloud(bd='<span class="bd y">!</span>'), '云朵 + 黄色三角或棕色感叹号', '账号需要注意，例如空间快满', '点开看提示'),
    (cloud(bd='<span class="bd b">i</span>'), '云朵 + 蓝色圆圈和 i', 'OneDrive 有消息或建议', '点开看'),
    (cloud(bd='<span class="bd r"><span class="noent"></span></span>'), '云朵 + 红色"禁止"标志', '账号被阻止', '截图找 IT'),
    (cloud('gray', '<span class="bar"></span>'), '灰色云朵带一道斜线', '没有登录，或者没装完', '按第 4 章登录'),
]
t = '<table class="grid" style="width:860px;background:#fff"><tr><th style="width:70px">图标</th><th style="width:220px">样子</th><th>意思</th><th style="width:230px">怎么办</th></tr>'
for r in crow:
    t += f'<tr><td class="center" style="padding:10px">{r[0]}</td><td>{r[1]}</td><td>{r[2]}</td><td>{r[3]}</td></tr>'
t += '</table>'
write('nb06-03-任务栏云朵的状态', 'fig', ST + EXTRA + t)

# 04 齿轮菜单（界面示意图）
s = rd('ch16-06-齿轮菜单.html')
s = re.sub(r'<div class="note"[^>]*>.*?</div>',
           NOTE.format('点弹出窗口右上角的齿轮（红框）。「设置」打开 OneDrive 设置窗口；「暂停同步」可选 2、8、24 小时；「退出 OneDrive」（橙框）会让它完全停止，不再同步，直到你重新打开它或重启电脑。'), s)
open(os.path.join(SRC, 'nb06-04-齿轮菜单.html'), 'w', encoding='utf-8').write(s)
print('ok')
