#!/bin/bash
# 第 1 章正文输出的测量命令（先运行 tools/setup-rootfs.sh）
T=/projects/sandbox/.tools
$T/urun.sh 't(){ echo "\$ $1"; bash -c "$1" 2>&1; }; t "cat /etc/os-release"; t "uname -r"; t "dpkg -S /usr/bin/bash /usr/bin/ls /usr/bin/apt"; t "apt-cache show bash | grep -E \"^(Maintainer|Original-Maintainer)\""; t "grep -m1 License: /usr/share/doc/bash/copyright /usr/share/doc/rust-coreutils/copyright"; t "cat /etc/os-releases"; t "uname -R"; t "grep -v ^# /etc/apt/sources.list"; t "cat /etc/apt/sources.list"'
$T/urun.sh 'for c in "yum install nginx" "dnf install nginx"; do echo "\$ $c"; bash -ic "$c" 2>&1 | grep -v "cannot set terminal\|no job control"; done'
