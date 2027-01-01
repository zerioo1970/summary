#!/bin/bash
# asrun.sh UID '命令'：真正的 chroot，以指定 UID 运行（权限检查真实）。PATH 里 /opt/gnushim 把 gnu* 命令换回原名。
# 限制：进程的组始终是宿主的 64321（没有 CAP_SETGID）。演示「在组里」时，临时在 /etc/group 里给 64321 起名。
R=/projects/sandbox/.tools/u2604
u=$1; shift
name=$(awk -F: -v u="$u" '$3==u {print $1}' $R/etc/passwd)
exec chroot $R /usr/bin/setpriv --reuid="$u" --keep-groups /usr/bin/gnuenv -i HOME=/home/$name USER=$name LOGNAME=$name SHELL=/bin/bash LANG=C.UTF-8 PATH=/opt/gnushim:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin /bin/bash -c "if [ -d ~ ]; then cd ~; else cd /tmp; fi; $*"
