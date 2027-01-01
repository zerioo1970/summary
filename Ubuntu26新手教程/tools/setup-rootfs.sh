#!/bin/bash
# 重建写作用的 Ubuntu 26.04.1 根文件系统 /projects/sandbox/.tools/u2604（沙箱重置后运行）
set -e
D=$(cd "$(dirname "$0")" && pwd); T=/projects/sandbox/.tools; R=$T/u2604
cd $T
[ -f ubuntu-base-26.04.1-base-amd64.tar.gz ] || curl -sSLO https://cdimage.ubuntu.com/ubuntu-base/releases/26.04/release/ubuntu-base-26.04.1-base-amd64.tar.gz
rm -rf $R; mkdir -p $R; tar -xzf ubuntu-base-26.04.1-base-amd64.tar.gz -C $R
chown -R 0:0 $R/var/cache/apt $R/var/lib/apt $R/var/log
# 用户 zhang（uid 1000），和 WSL 里第一次创建的用户一样属于 sudo 组
echo 'zhang:x:1000:1000:zhang:/home/zhang:/bin/bash' >> $R/etc/passwd
echo 'zhang:x:1000:' >> $R/etc/group
sed -i 's/^sudo:x:27:$/sudo:x:27:zhang/' $R/etc/group
mkdir -p $R/home/zhang; cp $R/etc/skel/.bashrc $R/etc/skel/.profile $R/etc/skel/.bash_logout $R/home/zhang/; chown -R 1000:1000 $R/home/zhang
cp $D/run.sh $D/urun.sh $T/
# 只装需要的包，不做整体 upgrade（libc6 升级在沙箱里会失败）
$T/run.sh 'apt-get -o APT::Sandbox::User=root update -qq && DEBIAN_FRONTEND=noninteractive apt-get -o APT::Sandbox::User=root install -y -qq --no-install-recommends command-not-found distro-info sudo-rs file >/dev/null 2>&1; apt-get -o APT::Sandbox::User=root update -qq; dpkg -l command-not-found distro-info sudo-rs file | grep ^ii'
# crun.sh 用的设备文件（chroot 里不能挂载 /dev，直接建设备节点）
for d in "null c 1 3" "zero c 1 5" "tty c 5 0" "random c 1 8" "urandom c 1 9"; do set -- $d; rm -f $R/dev/$1; mknod -m 666 $R/dev/$1 $2 $3 $4; done
cp $D/crun.sh $T/
# urun.sh 的家目录（宿主 root 拥有，命名空间里显示为 zhang）
mkdir -p $T/uhome; cp -n $R/etc/skel/.bashrc $R/etc/skel/.profile $R/etc/skel/.bash_logout $T/uhome/; chown -R 0:0 $T/uhome
