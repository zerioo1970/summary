#!/bin/bash
# 第 2 章正文输出的测量命令（先运行 tools/setup-rootfs.sh）
T=/projects/sandbox/.tools
$T/urun.sh 't(){ echo "\$ $1"; bash -c "$1" 2>&1; }; t "lsb_release -a"; t "ubuntu-distro-info --supported -f"; t "grep -E \"^version|^26.04\" /usr/share/distro-info/ubuntu.csv"; t "grep -E \"^(24.04|26.10|27.04)\" /usr/share/distro-info/ubuntu.csv"; t "readlink -f /usr/bin/sudo"; t "dpkg -S /usr/lib/cargo/bin/sudo"; t "ls --version | head -1"; t "cp --version | head -1"; t "gnuls --version | head -1"; t "apt-cache policy nginx fastfetch"; t "ubuntu-distro-info --series=resolut -f"; t "ls --versoin"; t "apt --version"'
