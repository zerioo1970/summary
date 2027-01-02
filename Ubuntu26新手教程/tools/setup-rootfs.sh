#!/bin/bash
# 重建写作用的根文件系统 /projects/sandbox/.tools/u2604（沙箱重置后运行）。
# 用的是 Ubuntu 官方的 WSL 安装包 ubuntu-26.04.1-wsl-amd64.wsl，也就是读者 wsl --install Ubuntu-26.04 装上的同一个文件，
# 所以预装的软件、配置文件和读者的 WSL 一样（只是没有 WSL 的内核和 systemd）。
set -e
D=$(cd "$(dirname "$0")" && pwd); T=/projects/sandbox/.tools; R=$T/u2604
cd $T
F=ubuntu-26.04.1-wsl-amd64.wsl
[ -f $F ] || curl -sSLO https://releases.ubuntu.com/26.04.1/$F
echo "48d56724b5c8e60f24893e83e73bbb58c60b3ca22fba3da977075420acd54104  $F" | sha256sum -c
rm -rf $R; mkdir -p $R; tar -xzf $F -C $R --numeric-owner
# 按 /usr/lib/wsl/wsl-setup 的做法建用户 zhang：adduser 后加入 adm,cdrom,sudo,dip,plugdev，写进 wsl.conf 的 [user]
chroot $R /usr/sbin/adduser --quiet --gecos '' --disabled-password zhang 2>/dev/null || true
echo 'zhang:Zhang#2026' | chroot $R /usr/sbin/chpasswd
chroot $R /usr/sbin/usermod zhang -aG adm,cdrom,sudo,dip,plugdev || true
printf '\n[user]\ndefault=zhang\n' >> $R/etc/wsl.conf
# crun.sh 用的设备文件（沙箱的 /projects 是 nodev，设备文件只能看不能用）
for d in "null c 1 3" "zero c 1 5" "tty c 5 0" "random c 1 8" "urandom c 1 9"; do set -- $d; rm -f $R/dev/$1; mknod -m 666 $R/dev/$1 $2 $3 $4; chgrp 0 $R/dev/$1; done
cp $D/run.sh $D/urun.sh $D/crun.sh $T/
# urun.sh 的家目录（宿主 root 拥有，命名空间里显示为 zhang）
rm -rf $T/uhome; mkdir -p $T/uhome; cp $R/etc/skel/.bashrc $R/etc/skel/.profile $R/etc/skel/.bash_logout $T/uhome/; chown -R 0:0 $T/uhome
chown -R 0:0 $R/var/cache/apt $R/var/lib/apt
$T/run.sh 'apt-get -o APT::Sandbox::User=root update -qq 2>&1 | tail -1'
