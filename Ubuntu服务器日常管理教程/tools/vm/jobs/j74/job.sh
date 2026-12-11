P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
echo "# --- 模拟安装程序的 LVM 布局（在 sdc 上）"
parted -s /dev/sdc mklabel gpt mkpart efi fat32 1MiB 1GiB mkpart boot ext4 1GiB 3GiB mkpart lvm 3GiB 100% set 3 lvm on >/dev/null
pvcreate -q /dev/sdc3; vgcreate -q ubuntu-vg /dev/sdc3; lvcreate -q -y -l 50%VG -n ubuntu-lv ubuntu-vg; mkfs.ext4 -q /dev/ubuntu-vg/ubuntu-lv
mkdir -p /mnt/lvroot; mount /dev/ubuntu-vg/ubuntu-lv /mnt/lvroot
P 'lsblk /dev/sdc'
P sudo pvs
P sudo vgs
P sudo lvs
P 'df -h /mnt/lvroot'
P 'ls -l /dev/ubuntu-vg/ /dev/mapper/'
P 'sudo vgdisplay ubuntu-vg | grep -E "VG Size|PE Size|Total PE|Alloc PE|Free  PE"'
P 'sudo lvdisplay /dev/ubuntu-vg/ubuntu-lv | grep -E "LV Path|LV Name|VG Name|LV Size"'
echo "# --- 只扩逻辑卷、不扩文件系统"
P sudo lvextend -L +5G /dev/ubuntu-vg/ubuntu-lv
P sudo lvs
P 'df -h /mnt/lvroot'
P sudo resize2fs /dev/ubuntu-vg/ubuntu-lv
P 'df -h /mnt/lvroot'
echo "# --- 一步扩完"
P sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv
P sudo vgs
P 'df -h /mnt/lvroot'
P sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv
echo "# --- 加一块新盘"
P 'lsblk /dev/sdd'
P sudo pvcreate /dev/sdd
P sudo wipefs -a /dev/sdd
P sudo pvcreate /dev/sdd
P sudo vgextend ubuntu-vg /dev/sdd
P sudo pvs
P sudo vgs
P sudo lvextend -r -L +3G /dev/ubuntu-vg/ubuntu-lv
P sudo lvs
P 'df -h /mnt/lvroot'
P sudo lvcreate -L 1G -n data-lv ubuntu-vg
P sudo lvs
P 'sudo lvextend -L +10G /dev/ubuntu-vg/data-lv'
P 'lsblk /dev/sdc /dev/sdd'
umount /mnt/lvroot
