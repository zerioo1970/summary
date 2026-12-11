export DEBIAN_FRONTEND=noninteractive
apt-get install -y -q zip unzip >/dev/null 2>&1
P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P lsblk
P lsblk -f
P 'lsblk -o NAME,SIZE,TYPE,FSTYPE,MOUNTPOINTS /dev/sda'
P sudo blkid
P df -hT
P df -hT -x tmpfs -x devtmpfs -x efivarfs
P findmnt /
P findmnt --real
P cat /etc/fstab
P 'ls -l /dev/disk/by-uuid/'
P sudo fdisk -l /dev/sda
P sudo parted /dev/sdb print
P 'ls /sys/block'
P 'cat /sys/block/sda/queue/rotational'
P 'lsblk -d -o NAME,SIZE,ROTA,TRAN,MODEL'
P 'mount | grep " / "'
