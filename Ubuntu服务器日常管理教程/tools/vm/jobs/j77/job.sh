P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'systemctl --failed --no-pager | head -3'
echo "# --- 只读"
P 'sudo mount -o remount,ro /data'
P 'touch /data/test.txt'
P 'findmnt /data'
P 'grep " /data " /proc/mounts'
P 'sudo mount -o remount,rw /data'
P 'touch /data/test.txt && echo 可以写了'
rm -f /data/test.txt
echo "# --- 磁盘出错 -> 自动只读"
mkfs.ext4 -q /dev/ubuntu-vg/data-lv
S=$(blockdev --getsz /dev/ubuntu-vg/data-lv)
dmsetup create flaky --table "0 $S linear /dev/ubuntu-vg/data-lv 0"
mkdir -p /mnt/flaky; mount -o errors=remount-ro /dev/mapper/flaky /mnt/flaky
mkdir /mnt/flaky/app; for i in 1 2 3; do echo data$i > /mnt/flaky/app/f$i.txt; done; sync
dmesg -C
dmsetup suspend flaky; dmsetup load flaky --table "0 $S error"; dmsetup resume flaky
P 'echo hello > /mnt/flaky/app/new.txt; sync'
P 'ls /mnt/flaky/app'
sleep 2
P 'touch /mnt/flaky/app/x'
P 'findmnt /mnt/flaky'
P 'sudo dmesg | grep -E "I/O error|EXT4-fs|Remounting" | head -6'
P "sudo journalctl -k -p err --no-pager | tail -4"
umount -l /mnt/flaky 2>/dev/null; dmsetup remove -f flaky 2>/dev/null
echo "# --- fsck"
P 'sudo e2fsck -f /dev/sdb1'
P 'sudo e2fsck -n /dev/sdb1 | head -3'
mkfs.ext4 -q /dev/ubuntu-vg/data-lv; mkdir -p /mnt/t; mount /dev/ubuntu-vg/data-lv /mnt/t
mkdir /mnt/t/www; for i in $(seq 1 20); do echo page$i > /mnt/t/www/p$i.html; done; umount /mnt/t
I=$(debugfs -R "stat /www/p7.html" /dev/ubuntu-vg/data-lv 2>/dev/null | sed -n 's/^Inode: \([0-9]*\).*/\1/p')
debugfs -w -R "clri <$I>" /dev/ubuntu-vg/data-lv >/dev/null 2>&1
P 'sudo umount /dev/ubuntu-vg/data-lv'
P 'sudo e2fsck -f -y /dev/ubuntu-vg/data-lv'
P 'sudo e2fsck -f /dev/ubuntu-vg/data-lv'
P 'sudo mount /dev/ubuntu-vg/data-lv /mnt/t && ls /mnt/t/www | wc -l && ls /mnt/t/lost+found'
umount /mnt/t
P "sudo tune2fs -l /dev/sdb1 | grep -E 'Filesystem state|Mount count|Last checked|Last mount time'"
echo "# --- SMART"
P 'sudo smartctl -i /dev/sda'
P 'sudo smartctl -H /dev/sda'
P 'sudo smartctl -a /dev/sda | head -30'
