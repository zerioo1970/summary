#!/bin/bash
# 用真正的 chroot 以 uid 1000（zhang）运行命令：文件属主、属组、权限检查都是真实的。crun.sh '命令'
# 限制：沙箱不能挂载 /proc，uutils 版命令（ls、cat、id 等）会崩溃，所以这里只能用 GNU 版：gnuls、gnucat、gnuid……
#       沙箱没有 CAP_SETGID，进程的组仍是宿主的 64321，新建的文件属组会显示成 64321，演示属组时不要用这里新建的文件。
R=/projects/sandbox/.tools/u2604
exec chroot $R /usr/bin/setpriv --reuid=1000 --keep-groups /usr/bin/gnuenv -i HOME=/home/zhang USER=zhang LOGNAME=zhang SHELL=/bin/bash LANG=C.UTF-8 PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin /bin/bash -c "cd ~; $1"
