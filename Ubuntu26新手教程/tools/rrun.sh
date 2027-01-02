#!/bin/bash
# rrun.sh：用真正的 chroot 以 root 运行命令（文件属主真实，可以 adduser、chown 到别的用户）。
# 限制同 crun.sh：不能挂 /proc，uutils 命令会崩溃，所以 PATH 最前面放 /opt/gnushim（gnu* 命令换回原名）。
R=/projects/sandbox/.tools/u2604
exec chroot $R /usr/bin/gnuenv -i HOME=/root USER=root LOGNAME=root SHELL=/bin/bash LANG=C.UTF-8 PATH=/opt/gnushim:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin /bin/bash -c "$1"
