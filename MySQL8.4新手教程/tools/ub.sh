#!/bin/bash
# 在 Ubuntu 26.04 根文件系统（.tools/u2604）里以 root 运行命令。用法：tools/ub.sh '命令'
# 写作环境不能新挂 /proc，只能把宿主的 /proc 只读绑进去；没有 systemd，systemctl 类命令无法实测。
T=/projects/sandbox/.tools
exec bwrap --unshare-user --uid 0 --gid 0 --bind $T/u2604 / --dev-bind /dev /dev --ro-bind /proc /proc --tmpfs /tmp \
  --setenv LANG C.UTF-8 --setenv LC_ALL C.UTF-8 --setenv HOME /root --setenv TERM xterm \
  --setenv PATH /usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin -- /bin/bash -c "$1"
