"""在伪终端里运行 mysql 客户端，逐行输入会话文件里的内容，打印和真实终端一样的输出。

会话文件格式（一行一条）：
  $ mysql -u root -p          以 $ 开头：要运行的客户端命令（用 PS C:\\Users\\zhang> 提示符显示）
  pw Root#2026                回答 Enter password:（不显示）
  其余行                      原样输入给 mysql>；空行也会输入
  # 开头                      注释，跳过
"""
import os, pty, sys, time, select, re, shlex
T = '/projects/sandbox/.tools'
BIN = T + '/mysql84/bin/'
env = dict(os.environ, TERM='dumb', LD_LIBRARY_PATH=T + '/lib', HOME=T + '/home', MYSQL_HISTFILE='/dev/null', TZ='Asia/Shanghai')

def run(argv, lines):
    pid, fd = pty.fork()
    if pid == 0:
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
            if not read(0.3): return False
            tail = out[-12:]
            if tail.endswith(b'mysql> ') or tail.endswith(b'    -> ') or tail.endswith(b'password: ') or tail.endswith(b"'> ") or tail.endswith(b'"> '):
                return True
        return True
    alive = wait_prompt()
    for ln in lines:
        if not alive: break
        if ln.startswith('pw '):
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
        # 读者在 Windows 上连本机；写作环境用 TCP 连 127.0.0.1，效果一样
        if real[0] in ('mysql', 'mysqladmin', 'mysqldump', 'mysqlshow') and '-h' not in real:
            real += ['-h', '127.0.0.1']
        print('PS C:\\Users\\zhang> ' + cmd)
        sys.stdout.write(run(real, lines))
        print()

main(sys.argv[1])
