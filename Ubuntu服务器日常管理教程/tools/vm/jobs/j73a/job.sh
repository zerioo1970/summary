P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
# 准备第 3-3 章的网站目录
groupadd -g 1004 webadmin; usermod -aG webadmin ubuntu
mkdir -p /srv/www/shop/html /srv/www/shop/logs; echo '<h1>Shop</h1>' > /srv/www/shop/html/index.html
chown -R root:webadmin /srv/www/shop/html; chmod 2775 /srv/www/shop/html; chown www-data:www-data /srv/www/shop/logs
cp /etc/fstab /root/fstab.orig
P 'lsblk -o NAME,SIZE,TYPE,FSTYPE,MOUNTPOINTS /dev/sdb'
P sudo parted /dev/sdb print
P sudo parted /dev/sdb mklabel gpt
P sudo parted /dev/sdb print
P sudo parted -a optimal /dev/sdb mkpart data ext4 0% 100%
P sudo parted /dev/sdb print
P 'lsblk /dev/sdb'
P sudo mkfs.ext4 -L data /dev/sdb1
P 'sudo blkid /dev/sdb1'
P sudo mkdir /data
P 'ls -la /data'
P sudo mount /dev/sdb1 /data
P 'df -hT /data'
P 'ls -la /data'
P 'findmnt /data'
P sudo umount /data
P 'findmnt /data; echo "退出码 $?"'
U=$(blkid -s UUID -o value /dev/sdb1)
P "blkid -s UUID -o value /dev/sdb1"
P sudo cp /etc/fstab /root/fstab.bak
P "echo 'UUID=$U  /data  ext4  defaults,nofail  0  2' | sudo tee -a /etc/fstab"
P 'cat /etc/fstab'
P sudo findmnt --verify
P sudo systemctl daemon-reload
P sudo mount -a
P 'findmnt /data'
P 'df -h /data'
echo "# --- 迁移网站"
P 'ls -l /srv/www/shop/html'
P sudo systemctl stop nginx
P 'sudo rsync -a /srv/www/ /data/www/'
P 'ls -ld /data/www/shop/html /srv/www/shop/html'
P 'ls -l /data/www/shop/html'
P sudo mv /srv/www /srv/www.old
P sudo ln -s /data/www /srv/www
P 'ls -l /srv'
P 'namei -l /srv/www/shop/html/index.html'
P sudo systemctl start nginx
P 'systemctl is-active nginx'
P 'findmnt -T /srv/www/shop/html'
P 'diff -r /srv/www.old /data/www && echo 内容一致'
