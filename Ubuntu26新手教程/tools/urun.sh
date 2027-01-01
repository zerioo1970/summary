#!/bin/bash
# 以普通用户 zhang 在 Ubuntu 26.04 根文件系统里运行命令：urun.sh '命令'
R=/projects/sandbox/.tools/u2604
# EXTRA 里可以放额外的 bwrap 参数，例如用 --ro-bind 把一个权限为 000 的文件盖在 /etc/shadow 上，模拟普通用户读不了
exec bwrap --ro-bind $R / --dev /dev --proc /proc --tmpfs /tmp --tmpfs /run --dir /run/systemd/resolve --ro-bind /etc/resolv.conf /run/systemd/resolve/stub-resolv.conf --bind /projects/sandbox/.tools/uhome /home/zhang $EXTRA --cap-drop ALL --unshare-user --uid 1000 --gid 1000 --hostname ZHANG-PC --unshare-uts --clearenv --setenv LANG C.UTF-8 --setenv USER zhang --setenv LOGNAME zhang --setenv SHELL /bin/bash --setenv HOME /home/zhang --setenv PATH /usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin --chdir /home/zhang -- /bin/bash -c "$1"
