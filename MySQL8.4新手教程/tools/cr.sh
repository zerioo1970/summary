#!/bin/bash
# 在 Ubuntu 26.04 根文件系统里用真正的 chroot 以 root 运行命令（能 chown、能切换到 mysql 用户）。
# 写作环境不能挂 /proc，uutils 版命令没有 /proc 会崩溃，所以根文件系统里的 uutils 链接已改指向 GNU 版（gnuls 等）。
T=/projects/sandbox/.tools/u2604
exec env -i PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin LANG=C.UTF-8 HOME=/root TERM=xterm chroot $T /bin/bash -c "$1"
