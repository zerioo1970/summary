P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
mkdir -p /var/log/shopapp /home/ubuntu/backup
fallocate -l 6G /var/log/shopapp/debug.log
fallocate -l 2G /home/ubuntu/backup/site-old.tar.gz
dd if=/dev/zero of=/var/log/shopapp/access.log bs=1M count=300 status=none
P findmnt -T /var/log
P df -h /
P 'sudo du -xh --max-depth=1 / 2>/dev/null | sort -h | tail -6'
P 'sudo du -xh --max-depth=1 /var 2>/dev/null | sort -h | tail -4'
P 'sudo du -sh /var/log/* 2>/dev/null | sort -h | tail -4'
P 'sudo find / -xdev -type f -size +500M -exec ls -lh {} + 2>/dev/null'
P 'fallocate -l 3G /home/ubuntu/more.img'
P 'df -h /'
P 'echo test > /home/ubuntu/new.txt'
P 'rm -f /home/ubuntu/more.img'
P sudo journalctl --disk-usage
P 'sudo journalctl --vacuum-size=20M'
P 'sudo du -sh /var/cache/apt'
P sudo apt clean
P 'sudo du -sh /var/cache/apt'
P "dpkg -l 'linux-image-*' | grep '^ii'"
P 'uname -r'
P 'sudo apt autoremove --purge --dry-run | head -5'
echo "# --- deleted but open"
python3 -c "import time;f=open('/var/log/shopapp/debug.log','a');time.sleep(600)" &
sleep 1
P 'df -h / | tail -1'
P 'sudo rm /var/log/shopapp/debug.log'
P 'df -h / | tail -1'
P 'sudo lsof +L1'
P 'sudo lsof +L1 | awk "NR>1{print \$2}" | sort -u'
P 'sudo kill $(sudo lsof -t +L1)'
sleep 1
P 'df -h / | tail -1'
echo "# --- truncate"
P 'ls -lh /var/log/shopapp/access.log'
P 'sudo truncate -s 0 /var/log/shopapp/access.log'
P 'ls -lh /var/log/shopapp/access.log'
echo "# --- inodes"
parted -s /dev/sdd mklabel gpt mkpart small ext4 1MiB 200MiB
mkfs.ext4 -q -N 2000 /dev/sdd1
mkdir -p /mnt/small && mount /dev/sdd1 /mnt/small && mkdir /mnt/small/sessions
for i in $(seq 1 2500); do echo x > /mnt/small/sessions/s$i 2>/dev/null || break; done
P 'echo hello > /mnt/small/sessions/new.txt'
P 'df -h /mnt/small'
P 'df -i /mnt/small'
P 'df -i /'
P 'sudo find /mnt/small -xdev -type f | cut -d/ -f1-4 | sort | uniq -c | sort -rn | head -3'
umount /mnt/small
rm -rf /var/log/shopapp /home/ubuntu/backup /home/ubuntu/new.txt
