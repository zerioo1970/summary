"""在伪终端里以 zhang 运行一个全屏程序（nano、vim 等），按脚本发送按键，在指定时刻把整个屏幕（80x24）截下来。
用法：python3 tools/screen.py 脚本文件
脚本每行一条指令：
  run 命令          启动（在 urun.sh 里以 zhang 运行，TERM=xterm-256color）
  keys 文本         发送按键，支持 \\r \\e \\x18 等 Python 转义
  wait 秒
  shot 标题         打印当前屏幕（去掉右侧空白），前后加分隔线
"""
import os, pty, sys, time, select, codecs
sys.path.insert(0, '/projects/sandbox/.tools/pylib')
import pyte
_sgr = pyte.Screen.select_graphic_rendition
pyte.Screen.select_graphic_rendition = lambda self, *a, **k: _sgr(self, *a)  # vim 会发带 private 参数的 SGR
W, H = 80, 24
screen = pyte.Screen(W, H); stream = pyte.ByteStream(screen)
fd = None
def pump(t):
    end = time.time() + t
    while time.time() < end:
        r, _, _ = select.select([fd], [], [], 0.05)
        if r:
            try: d = os.read(fd, 65536)
            except OSError: return
            stream.feed(d)
for line in open(sys.argv[1], encoding='utf-8'):
    line = line.rstrip('\n')
    if not line or line.startswith('#'): continue
    cmd, _, arg = line.partition(' ')
    if cmd == 'run':
        pid, fd = pty.fork()
        if pid == 0:
            os.environ.update(COLUMNS=str(W), LINES=str(H))
            os.execvp('/projects/sandbox/.tools/urun.sh', ['urun.sh', f'export TERM=xterm-256color; stty cols {W} rows {H}; cd ~; {arg}'])
        import fcntl, termios, struct
        fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack('HHHH', H, W, 0, 0))
        pump(1.5)
    elif cmd == 'keys':
        os.write(fd, codecs.decode(arg.replace(chr(92)+'e', chr(92)+'x1b'), 'unicode_escape').encode('latin-1')); pump(0.6)
    elif cmd == 'wait':
        pump(float(arg))
    elif cmd == 'shot':
        pump(0.5)
        print(f'===== {arg} =====')
        lines = [l.rstrip() for l in screen.display]
        print('\n'.join(lines))
        print('=' * 30)
