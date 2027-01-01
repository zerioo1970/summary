"""在伪终端里运行 mysql 客户端，逐行输入会话文件里的内容，打印和真实终端一样的输出。

会话文件格式（一行一条）：
  $ mysql -u root -p          以 $ 开头：要运行的客户端命令（用 PS C:\\Users\\zhang> 提示符显示）
  pw Root#2026                回答 Enter password:（不显示）
  其余行                      原样输入给 mysql>；空行也会输入
  # 开头                      注释，跳过
  ^C                          发送 Ctrl+C
"""
import os, pty, sys, time, select, re, shlex
T = '/projects/sandbox/.tools'
BIN = T + '/mysql84/bin/'
env = dict(os.environ, TERM='dumb', LD_LIBRARY_PATH=T + '/lib', HOME=T + '/home', MYSQL_HISTFILE='/dev/null', TZ='Asia/Shanghai')

UB = os.environ.get('UB')  # UB=1：在 Ubuntu 26.04 根文件系统里（chroot）运行，提示符显示为 ubuntu@web01:~$
ROOTFS = T + '/u2604'
def run(argv, lines):
    pid, fd = pty.fork()
    if pid == 0:
        if UB and argv[0] == 'mysql' and '-p' in argv:
            # Ubuntu 的 mysql 从 /dev/tty 读密码，chroot 里没有 /dev/tty；改用同版本（8.4.13）的官方客户端，连 chroot 里服务器的套接字
            sock = ['-h', '127.0.0.1'] if '-h' in argv else ['--socket=' + ROOTFS + '/run/mysqld/mysqld.sock']
            os.execve(BIN + 'mysql', [x for x in argv if x not in ('-h', '127.0.0.1')] + sock, env)
        if UB:
            e = {'PATH': '/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin', 'LANG': 'C.UTF-8', 'HOME': '/root', 'TERM': 'dumb', 'MYSQL_HISTFILE': '/dev/null'}
            os.execve('/usr/sbin/chroot', ['chroot', ROOTFS] + argv, e)
        os.execve(BIN + argv[0], argv, env)
    out = b''
    def read(timeout):
        nonlocal out
        end = time.time() + timeout
        while time.time() < end:
            r, _, _ = select.select([fd], [], [], 0.05)
            if r:
                try: b = os.read(fd, 65536)
                except OSError: return False
                if not b: return False
                out += b; end = time.time() + 0.3  # 有新输出就再等一会儿
        return True
    def wait_prompt(t=15):
        end = time.time() + t
        while time.time() < end:
            n = len(out)
            if not read(0.3): return False
            # 交互程序（如 mysql_secure_installation）的提问各不相同：输出停下来 1 秒就当作在等输入
            if len(out) == n and time.time() > end - t + 1 and out.rstrip(b' ').endswith((b':', b'?', b')')): return True
            tail = out[-12:]
            if tail.endswith(b'mysql> ') or tail.endswith(b'    -> ') or tail.endswith(b'password: ') or tail.endswith(b"'> ") or tail.endswith(b'"> '):
                return True
        return True
    alive = wait_prompt()
    for ln in lines:
        if not alive: break
        if ln == '^C':
            os.write(fd, b'\x03')
        elif ln.startswith('pw '):
            os.write(fd, ln[3:].encode() + b'\n')
        else:
            os.write(fd, ln.encode() + b'\n')
        alive = wait_prompt()
    read(1)
    try: os.waitpid(pid, 0)
    except ChildProcessError: pass
    s = out.decode('utf-8', 'replace').replace('\r\n', '\n').replace('\r', '')
    return s

def main(path):
    blocks, cur = [], None
    for raw in open(path, encoding='utf-8').read().split('\n'):
        if raw.startswith('#'): continue
        if raw.startswith('$ '):
            cur = [raw[2:], []]; blocks.append(cur)
        elif cur is not None:
            cur[1].append(raw)
    for cmd, lines in blocks:
        while lines and lines[-1] == '': lines.pop()
        argv = shlex.split(cmd)
        real = list(argv)
        if UB:
            # 写作环境里本来就是 root，sudo 去掉；TCP=1 的命令改用 TCP 连接（模拟不是以 root 身份运行的情况）
            if real[0] == 'sudo': real = real[1:]
            if os.environ.get('TCP') and real[0] == 'mysql' and cmd.startswith('mysql'): real += ['-h', '127.0.0.1']
            print('ubuntu@web01:~$ ' + cmd)
        else:
            # 读者在 Windows 上连本机；写作环境用 TCP 连 127.0.0.1，效果一样
            if real[0] in ('mysql', 'mysqladmin', 'mysqldump', 'mysqlshow') and '-h' not in real:
                real += ['-h', '127.0.0.1']
            print('PS C:\\Users\\zhang> ' + cmd)
        sys.stdout.write(run(real, lines))
        print()

main(sys.argv[1])
