#!/bin/bash
# 在 Ubuntu 26.04 根文件系统里以 root 运行命令：run.sh '命令'
R=/projects/sandbox/.tools/u2604
exec bwrap --bind $R / --dev /dev --proc /proc --tmpfs /tmp --tmpfs /run --dir /run/systemd/resolve --ro-bind /etc/resolv.conf /run/systemd/resolve/stub-resolv.conf --unshare-user --uid 0 --gid 0 --clearenv --setenv LANG C.UTF-8 --setenv HOME /root --setenv PATH /usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin -- /bin/bash -c "$1"
