P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
echo "# --- 重启之后"
P 'findmnt /data'
P 'ls -l /srv/www/shop/html'
P 'curl -s -o /dev/null -w "%{http_code}\n" http://localhost/'
echo "# --- 挂载到非空目录"
mkdir -p /mnt/demo; echo old > /mnt/demo/readme.txt
P 'ls /mnt/demo'
P 'sudo mount /dev/sdd1 /mnt/demo'
P 'ls /mnt/demo'
P 'sudo umount /mnt/demo'
P 'ls /mnt/demo'
echo "# --- umount 时目录正被使用"
(cd /data && sleep 30) &
sleep 1
P 'sudo umount /data'
P 'sudo lsof +D /data 2>/dev/null | head -3'
kill %1 2>/dev/null; sleep 1
echo "# --- fstab 写错"
P sudo cp /etc/fstab /root/fstab.good
P "echo 'UUID=11111111-2222-3333-4444-555555555555  /backup  ext4  defaults,nofail  0  2' | sudo tee -a /etc/fstab"
P sudo findmnt --verify
P sudo mkdir -p /backup
P sudo mount -a
P "echo 'UUID=9ee5b3fe-78c2-47a0-b153-9352c57bfd70  /data2  ext4  defualts  0  2' | sudo tee -a /etc/fstab"
P sudo findmnt --verify
P "sudo sed -i '\$d' /etc/fstab"
P 'tail -2 /etc/fstab'
systemctl daemon-reload
