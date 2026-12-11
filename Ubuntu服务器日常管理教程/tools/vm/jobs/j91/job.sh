P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
cd /home/ubuntu
echo "# --- 要备份什么"
P 'du -sh /srv/www/shop /etc 2>/dev/null'
P 'apt-mark showmanual | head -5; apt-mark showmanual | wc -l'
echo "# --- 备份服务器准备"
U 'ssh backup01 "sudo -n true" 2>&1 | head -2'
mkdir -p /backup/web01 && chown ubuntu:ubuntu /backup/web01
P 'ls -ld /backup/web01'
echo "# --- root 的密钥"
P 'ssh-keygen -t ed25519 -N "" -C "web01 backup" -f /root/.ssh/backup_ed25519'
P 'ls -l /root/.ssh/backup_ed25519*'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 true'
P 'ssh-keyscan -q backup01 >> /root/.ssh/known_hosts; ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 true'
P 'cat /root/.ssh/backup_ed25519.pub | su - ubuntu -c "cat >> ~/.ssh/authorized_keys"'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 "hostname; ls -ld /backup/web01"'
echo "# --- 安装运行"
P 'install -m 700 /mnt/job/server-backup.sh /usr/local/bin/server-backup.sh; ls -l /usr/local/bin/server-backup.sh'
P 'time /usr/local/bin/server-backup.sh'
P 'ls -l /var/backups/server/*/'
P 'cat /var/backups/server/*/SHA256SUMS'
P 'journalctl -t server-backup --no-pager'
P 'ssh -i /root/.ssh/backup_ed25519 ubuntu@backup01 "ls -l /backup/web01/*/"'
echo "# --- 多次运行，看保留份数"
for i in 1 2 3 4 5 6 7 8; do sleep 1; /usr/local/bin/server-backup.sh; done
P 'ls -1 /var/backups/server/'
P 'ls -1 /backup/web01/ | wc -l'
P 'du -sh /var/backups/server'
echo "# --- 校验"
P 'cd /var/backups/server/$(ls /var/backups/server | tail -1) && sha256sum -c SHA256SUMS'
P 'gzip -t /var/backups/server/*/www.tar.gz && echo 都没坏'
echo "# --- 定时器"
cp /mnt/job/server-backup.service /mnt/job/server-backup.timer /etc/systemd/system/
P 'systemd-analyze verify /etc/systemd/system/server-backup.service /etc/systemd/system/server-backup.timer 2>&1 | grep -v xfs_scrub'
P 'systemctl daemon-reload; systemctl enable --now server-backup.timer'
P 'systemctl list-timers server-backup.timer --no-pager | head -2'
P 'systemctl start server-backup.service; systemctl status server-backup.service --no-pager | head -9'
P 'journalctl -u server-backup.service -n 5 --no-pager'
echo "# --- 故障：备份服务器连不上"
P 'sed -i "s/^127.0.0.1 backup01/#127.0.0.1 backup01/" /etc/hosts; systemctl start server-backup.service'
P 'systemctl status server-backup.service --no-pager | head -4'
P 'journalctl -u server-backup.service -n 6 --no-pager'
sed -i "s/^#127.0.0.1 backup01/127.0.0.1 backup01/" /etc/hosts
P 'systemctl reset-failed server-backup.service; systemctl is-failed server-backup.service'
