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
mkdir -p $R/home/zhang; cp $R/etc/skel/.bashrc $R/etc/skel/.profile $R/home/zhang/; chown -R 1000:1000 $R/home/zhang
cp $D/run.sh $D/urun.sh $T/
# 只装需要的包，不做整体 upgrade（libc6 升级在沙箱里会失败）
$T/run.sh 'apt-get -o APT::Sandbox::User=root update -qq && DEBIAN_FRONTEND=noninteractive apt-get -o APT::Sandbox::User=root install -y -qq --no-install-recommends command-not-found distro-info sudo-rs >/dev/null 2>&1; apt-get -o APT::Sandbox::User=root update -qq; dpkg -l command-not-found distro-info sudo-rs | grep ^ii'
