"""在 u2604-oobe（删掉了 zhang 的副本）里用伪终端运行 Ubuntu 的 WSL 首次设置脚本 /usr/lib/wsl/wsl-setup，
按顺序回答提示，打印出屏幕上看到的内容。用法：python3 oobe.py [场景]
场景 ok：直接输入 zhang 和两次相同的密码；bad：先输入大写用户名、两次不同的密码，再改正。"""
import os, pty, re, sys, time, select
O = '/projects/sandbox/.tools/u2604-oobe'
scene = sys.argv[1] if len(sys.argv) > 1 else 'ok'
steps = {
 'ok':  [('user account: ', 'zhang\r'), ('New password: ', 'Zhang#2026\r'), ('Retype new password: ', 'Zhang#2026\r'), (r'\[Y/n/e\]: ', '\r')],
 'bad': [('user account: ', 'Zhang\r'), ('user account: ', 'zhang\r'), ('New password: ', 'Zhang#2026\r'), ('Retype new password: ', 'zhang2026\r'),
         (r'\[y/N\] ', 'y\r'), ('New password: ', 'Zhang#2026\r'), ('Retype new password: ', 'Zhang#2026\r'), (r'\[Y/n/e\]: ', '\x7fn\r')],
  'weak': [('user account: ', 'zhang\r'), ('New password: ', '123\r'), ('Retype new password: ', '123\r'), (r'\[y/N\] ', 'y\r'), ('New password: ', 'Zhang#2026\r'), ('Retype new password: ', 'Zhang#2026\r'), (r'\[Y/n/e\]: ', '\r')],
  'empty': [('user account: ', 'zhang\r'), ('New password: ', '\r'), ('Retype new password: ', '\r'), (r'\[y/N\] ', 'y\r'), ('New password: ', 'Zhang#2026\r'), ('Retype new password: ', 'Zhang#2026\r'), (r'\[Y/n/e\]: ', '\r')],
}[scene]
env = ['HOME=/root', 'TERM=xterm', 'LANG=C.UTF-8', 'PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin', 'WSL_DISTRO_NAME=Ubuntu-26.04']
pid, fd = pty.fork()
if pid == 0:
    os.execvp('chroot', ['chroot', O, '/usr/bin/gnuenv', '-i', *env, '/usr/lib/wsl/wsl-setup'])
buf = b''; i = 0; t0 = time.time()
while time.time() - t0 < 30:
    r, _, _ = select.select([fd], [], [], 0.5)
    if r:
        try: d = os.read(fd, 4096)
        except OSError: break
        if not d: break
        buf += d
    if i < len(steps):
        text = buf.decode('utf-8', 'replace')
        # 只看最后一次回答之后的新内容
        if re.search(steps[i][0] + r'\S*$', text.split('\x00')[-1]):
            time.sleep(0.3); os.write(fd, steps[i][1].encode()); buf += b'\x00'; i += 1
out = buf.decode('utf-8', 'replace').replace('\x00', '')
out = re.sub(r'\x1b\[[0-9;?]*[A-Za-z]', '', out)
out = out.replace('\r\n', '\n')
# 处理退格：删掉前一个字符
while '\x7f' in out or '\x08' in out:
    out = re.sub(r'.[\x7f\x08]', '', out, count=1)
print(out.replace('\r', ''))
