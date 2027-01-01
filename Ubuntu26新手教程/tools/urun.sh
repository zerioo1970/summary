#!/bin/bash
# 以普通用户 zhang 在 Ubuntu 26.04 根文件系统里运行命令：urun.sh '命令'
R=/projects/sandbox/.tools/u2604
exec bwrap --ro-bind $R / --dev /dev --proc /proc --tmpfs /tmp --bind $R/home/zhang /home/zhang --unshare-user --uid 1000 --gid 1000 --hostname ZHANG-PC --unshare-uts --setenv LC_ALL C.UTF-8 --setenv HOME /home/zhang --setenv USER zhang --setenv PATH /usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin --chdir /home/zhang -- /bin/bash -c "$1"
