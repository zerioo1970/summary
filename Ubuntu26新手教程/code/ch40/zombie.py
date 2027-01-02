# zombie.py：制造一个僵尸进程（只用于演示）
# 父进程启动一个子进程，子进程马上结束，父进程故意不去「收尸」（不调用 wait），一直睡 300 秒
import os, time
pid = os.fork()
if pid == 0:          # 子进程
    os._exit(0)       # 马上结束
print("父进程", os.getpid(), "子进程", pid)
time.sleep(300)
