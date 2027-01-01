#!/bin/bash
# 第 3 章正文输出的测量命令（先运行 tools/setup-rootfs.sh）
T=/projects/sandbox/.tools
fix='s/^\([-dlcbps][rwxsStT-]\{9\}\)[.+]/\1/'
# 属主相关：真实 chroot，GNU 版 ls
$T/crun.sh 'gnuls -l /etc/passwd /etc/os-release /dev/null /dev/tty; gnuls -ld /etc /tmp /home/zhang /root; gnuls -l /etc/shadow; gnuls -ld /bin /sbin /lib' | sed "$fix"
# uutils 版命令和终端格式
rm -rf $T/uhome/ch03
$T/urun.sh 'export COLUMNS=80; t(){ echo "\$ $1"; script -qc "$1" /dev/null | tr -d "\r" | expand; }; mkdir ~/ch03; cd ~/ch03; t "touch Report.txt report.txt REPORT.txt"; t ls; t "cat report.TXT"; cp /usr/bin/gnudate notes.txt; echo hello > photo.jpg; t "file notes.txt photo.jpg /etc/passwd"; t ./notes.txt; touch .secret; t ls; t "ls -a"; t "ls -a ~"; t "touch a/b.txt"; t "head -3 /proc/meminfo"; t "stat -c \"%s %n\" /proc/meminfo"; t "wc -c /proc/meminfo"; t "cd /etc/passwd"; t "ls /"; t id; t whoami'
# 普通用户被拒绝：用权限 000 的文件和目录盖住 /etc/shadow、/root
mkdir -p $T/work/deny/rootdir; echo x > $T/work/deny/shadow; chmod 000 $T/work/deny/shadow $T/work/deny/rootdir
EXTRA="--ro-bind $T/work/deny/shadow /etc/shadow --ro-bind $T/work/deny/rootdir /root" $T/urun.sh 'cat /etc/shadow; ls /root; cd /root'
