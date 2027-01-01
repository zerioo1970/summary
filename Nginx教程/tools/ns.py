#!/usr/bin/env python3
"""用 Linux 命名空间进入 Ubuntu 根文件系统运行命令（替代 bwrap：当前沙箱去掉了 CAP_SYS_ADMIN，只能在用户命名空间里挂载）。
用法：python3 ns.py [--net] [--pty] -- 命令 参数...
  默认：新建网络命名空间（只有 lo），等同于旧脚本的 NONET=1
  --net：使用宿主机网络（apt 下载时用）
映射 uid/gid 0–65535，使 root、www-data、ubuntu 等用户都可用；/proc、/dev 绑定宿主机的，/tmp、/run 是新的 tmpfs。
"""
import ctypes, os, sys
R = os.environ.get("UROOT", "/projects/sandbox/.tools/u2604")
args = sys.argv[1:]
hostnet = "--net" in args[:args.index("--")]
cmd = args[args.index("--") + 1:]
libc = ctypes.CDLL(None, use_errno=True)
NEWNS, NEWUTS, NEWUSER, NEWNET, NEWPID = 0x20000, 0x4000000, 0x10000000, 0x40000000, 0x20000000
MS_BIND, MS_REC, MS_PRIVATE = 4096, 16384, 1 << 18
def mount(src, dst, fs, flags, data=None):
    if libc.mount(src.encode(), dst.encode(), fs.encode() if fs else None, flags, data.encode() if data else None) != 0:
        e = ctypes.get_errno(); raise OSError(e, f"mount {src} {dst}: {os.strerror(e)}")
r, w = os.pipe(); r2, w2 = os.pipe()
pid = os.fork()
if pid == 0:
    os.close(w); os.close(r2)
    flags = NEWUSER | NEWNS | NEWUTS | NEWPID | (0 if hostnet else NEWNET)
    if libc.unshare(flags) != 0: raise OSError(ctypes.get_errno(), "unshare")
    os.write(w2, b"1"); os.read(r, 1)          # 等父进程写好 uid/gid 映射
    os.setgid(0); os.setuid(0)
    try: os.setgroups([0])
    except OSError: pass
    # 新的 PID 命名空间：下一个 fork 出来的进程是其中的 1 号进程；它退出时，里面所有后台进程（nginx、dotnet）一起结束
    inner = os.fork()
    if inner:
        _, st = os.waitpid(inner, 0); os._exit(os.waitstatus_to_exitcode(st))
    mount("none", "/", None, MS_REC | MS_PRIVATE)
    mount(R, R, None, MS_BIND | MS_REC)
    try:
        mount("proc", R + "/proc", "proc", 0)         # 自己的 /proc：ps、pkill 只看到命名空间里的进程
    except OSError as e:
        pass  # 当前沙箱不允许挂新的 /proc（Operation not permitted），改绑宿主机的；ps/pkill 看到的是宿主机进程号，脚本里用 $! 记录进程号再 kill
        mount("/proc", R + "/proc", None, MS_BIND | MS_REC)
    mount("/dev", R + "/dev", None, MS_BIND | MS_REC)
    mount("/sys", R + "/sys", None, MS_BIND | MS_REC)
    for d in ("/tmp", "/run"): mount("tmpfs", R + d, "tmpfs", 0, "mode=1777" if d == "/tmp" else "mode=755")
    if hostnet: mount("/etc/resolv.conf", R + "/etc/resolv.conf", None, MS_BIND)
    libc.sethostname(b"web01", 5)
    os.chroot(R); os.chdir("/root")
    env = {"HOME": "/root", "TERM": "xterm", "LANG": "C.UTF-8", "COLUMNS": "100",
           "PATH": "/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin"}
    if os.path.exists("/usr/local/lib/gidshim.so"): env["LD_PRELOAD"] = "/usr/local/lib/gidshim.so"
    os.execve(cmd[0] if cmd[0].startswith("/") else "/usr/bin/" + cmd[0], cmd, env)
os.close(r); os.close(w2); os.read(r2, 1)
def wr(f, m):
    fd = os.open(f"/proc/{pid}/{f}", os.O_WRONLY)
    try: os.write(fd, m.encode())
    finally: os.close(fd)
wr("uid_map", "0 0 65536\n")
try:
    wr("gid_map", "0 0 65536\n")
except PermissionError:
    # 2026-12 下旬起沙箱连 CAP_SETGID 也去掉了：只能把自己的 gid 映射成 0，并禁止 setgroups。
    # 根文件系统里的 /usr/local/lib/gidshim.so 让 setgid/initgroups 假装成功（nginx、setpriv 切换到 www-data 时不报错）
    wr("setgroups", "deny")
    wr("gid_map", f"0 {os.getgid()} 1\n")
os.write(w, b"1")
_, st = os.waitpid(pid, 0)
sys.exit(os.waitstatus_to_exitcode(st))
