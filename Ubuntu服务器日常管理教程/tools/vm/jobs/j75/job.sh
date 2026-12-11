P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
mount /dev/ubuntu-vg/ubuntu-lv /mnt/lvroot 2>/dev/null
echo "# --- 普通分区 sdb1（/data）"
P 'lsblk /dev/sdb'
P 'df -h /data'
P 'sudo parted /dev/sdb print free'
P 'sudo growpart /dev/sdb1'
P 'sudo growpart /dev/sdb 1'
P 'lsblk /dev/sdb'
P 'df -h /data'
P 'sudo resize2fs /dev/sdb1'
P 'df -h /data'
P 'sudo growpart /dev/sdb 1'
echo "# --- LVM sdc3"
P 'lsblk /dev/sdc'
P 'sudo pvs'
P 'sudo growpart /dev/sdc 2'
P 'sudo growpart /dev/sdc 3'
P 'sudo pvs'
P 'sudo pvresize /dev/sdc3'
P 'sudo pvs'
P 'sudo vgs'
P 'sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv | tail -2'
P 'df -h /mnt/lvroot'
P 'lsblk /dev/sdc'
umount /mnt/lvroot
