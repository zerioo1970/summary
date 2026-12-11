export DEBIAN_FRONTEND=noninteractive
sed -i 's#http://archive.ubuntu.com/ubuntu#http://cn.archive.ubuntu.com/ubuntu#' /etc/apt/sources.list.d/ubuntu.sources
apt-get update -q 2>&1 | tail -2
apt-get install -y -q lvm2 parted smartmontools sysstat nginx ufw fail2ban rsync ncdu lsof xfsprogs tree cloud-guest-utils tmux htop 2>&1 | grep -E '^(Setting up (lvm2|parted|nginx|sysstat|rsync)|E:)'
apt-get clean
systemctl is-active nginx
df -h /
