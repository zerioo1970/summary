#!/usr/bin/env python3
"""像 pty_run.py 一样驱动交互程序，但用 pyte 模拟 80x24 终端，在指定时刻"拍下"整屏文字。
用于 nano 这类全屏程序。剧本 steps 里每项是 [等待秒数, 要发送的按键, 是否拍屏(可省)]。
按键里可写 {C-o} {C-x} {C-w} {C-_} {ENTER} {DOWN} 等。
用法：PYTHONPATH=/projects/sandbox/.tools/pylib python3 screen_run.py 剧本.json
"""
import json, os, pty, select, sys, time, pyte
R = os.environ.get("UROOT", "/projects/sandbox/.tools/u2604")
spec = json.load(open(sys.argv[1], encoding="utf-8"))
cmd = ["bwrap", "--unshare-net", "--clearenv", "--unshare-pid", "--die-with-parent", "--unshare-uts", "--hostname", "web01",
       "--bind", R, "/", "--dev", "/dev", "--proc", "/proc", "--tmpfs", "/run", "--tmpfs", "/tmp",
       "--setenv", "HOME", "/root", "--setenv", "TERM", "xterm", "--setenv", "LANG", "C.UTF-8",
       "--setenv", "PATH", "/usr/sbin:/usr/bin:/sbin:/bin", "/bin/bash", "-c", spec["setup"] + "\nexec " + spec["cmd"]]
KEYS = {"{C-o}": "\x0f", "{C-x}": "\x18", "{C-w}": "\x17", "{C-f}": "\x06", "{C-_}": "\x1f", "{ENTER}": "\r",
        "{DOWN}": "\x1b[B", "{UP}": "\x1b[A", "{END}": "\x1b[F", "{BS}": "\x7f", "{ESC}": "\x1b"}
screen = pyte.Screen(80, 24); stream = pyte.ByteStream(screen)
pid, fd = pty.fork()
if pid == 0:
    os.execvp(cmd[0], cmd)
import fcntl, termios, struct
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack("HHHH", 24, 80, 0, 0))
def pump(t):
    end = time.time() + t
    while time.time() < end:
        r, _, _ = select.select([fd], [], [], 0.05)
        if r:
            try: d = os.read(fd, 65536)
            except OSError: return
            if not d: return
            stream.feed(d)
for step in spec["steps"]:
    wait, keys = step[0], step[1]
    pump(wait)
    for k, v in KEYS.items(): keys = keys.replace(k, v)
    if keys: os.write(fd, keys.encode())
    if len(step) > 2 and step[2]:
        pump(0.8)
        print("\n".join(l.rstrip() for l in screen.display).rstrip("\n")); print("=" * 80)
