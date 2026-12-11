P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
B=/var/backups/server
echo "# --- 连不上时的完整日志"
sed -i "s/^127.0.0.1 backup01/#127.0.0.1 backup01/" /etc/hosts; systemctl start server-backup.service 2>/dev/null
P 'journalctl -u server-backup.service -n 9 --no-pager | head -4'
sed -i "s/^#127.0.0.1 backup01/127.0.0.1 backup01/" /etc/hosts; systemctl reset-failed server-backup.service
P 'ls -1 /var/backups/server | tail -3'
echo "# --- 演练1 网站被误删"
P 'ls /srv/www/shop/html | head; ls -l /srv/www/shop/html/index.html'
P 'curl -s -o /dev/null -w "%{http_code}\n" http://127.0.0.1/'
P 'grep -n "root" /etc/nginx/sites-available/default | head -3'
P 'rm -rf /srv/www/shop/html'
P 'last=$(ls -1d /var/backups/server/2* | sort -r | head -1); echo $last'
P 'tar -tzf $last/www.tar.gz | head -5'
P 'mkdir -p /tmp/restore && tar -xzf $last/www.tar.gz -C /tmp/restore && ls /tmp/restore/shop'
P 'diff -r /tmp/restore/shop/logs /srv/www/shop/logs | head -3'
P 'cp -a /tmp/restore/shop/html /srv/www/shop/ && ls -l /srv/www/shop/html | head -4'
P 'rm -rf /tmp/restore'
echo "# --- 演练2 本机备份也没了，从备份服务器拿回来"
P 'cp /etc/nginx/sites-available/default /root/default.now'
P 'echo "# 改坏" > /etc/nginx/sites-available/default'
P 'nginx -t'
P 'rm -rf /var/backups/server'
P 'ssh -i /root/.ssh/backup_ed25519 ubuntu@backup01 "ls -1 /backup/web01 | tail -3"'
P 'r=$(ssh -i /root/.ssh/backup_ed25519 ubuntu@backup01 "ls -1d /backup/web01/2* | sort -r | head -1"); echo $r'
P 'mkdir -p /root/restore && rsync -a -e "ssh -i /root/.ssh/backup_ed25519" ubuntu@backup01:$r /root/restore/ && ls -l /root/restore/*/'
P 'cd /root/restore/*/ && sha256sum -c SHA256SUMS'
P 'tar -tzf /root/restore/*/etc.tar.gz | grep sites-available'
P 'tar -xzf /root/restore/*/etc.tar.gz -C /root/restore etc/nginx/sites-available/default && ls -l /root/restore/etc/nginx/sites-available/'
P 'diff /root/restore/etc/nginx/sites-available/default /root/default.now && echo 和改坏之前一样'
P 'cp /root/restore/etc/nginx/sites-available/default /etc/nginx/sites-available/default && nginx -t && systemctl reload nginx'
P 'curl -s -o /dev/null -w "%{http_code}\n" http://127.0.0.1/'
echo "# --- 坏的备份"
P 'cd /root/restore/*/ && head -c 100000 www.tar.gz > /tmp/w && cat /tmp/w > www.tar.gz && sha256sum -c SHA256SUMS'
P 'tar -tzf /root/restore/*/www.tar.gz > /dev/null; echo "退出码 $?"'
echo "# --- 软件清单"
P 'head -3 /root/restore/*/packages.txt'
P 'apt-get install --simulate $(cat /root/restore/*/packages.txt) 2>/dev/null | tail -2'
P 'rm -rf /root/restore'
echo "# --- 练习2：健康检查发现备份失败"
cp /usr/local/bin/health-check.sh /root/hc.orig
python3 - <<'PY'
p='/usr/local/bin/health-check.sh'; s=open(p).read()
a='''# ---- 4. 网站'''
b='''# ---- 3b. 最近一次备份有没有失败 ----
if systemctl is-failed --quiet server-backup.service; then
    problems="${problems}最近一次备份失败，看 journalctl -u server-backup\\n"
fi

# ---- 4. 网站'''
assert a in s; s=s.replace(a,b,1); open(p,'w').write(s)
PY
P 'diff /root/hc.orig /usr/local/bin/health-check.sh'
P 'systemctl is-failed server-backup.service; echo $?'
su - ubuntu -c 'nohup python3 webhook-test.py > recv.log 2>&1 &'; sleep 2
sed -i "s/^127.0.0.1 backup01/#127.0.0.1 backup01/" /etc/hosts
P 'systemctl start server-backup.service'
P 'systemctl is-failed server-backup.service; echo $?'
P '/usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
sed -i "s/^#127.0.0.1 backup01/127.0.0.1 backup01/" /etc/hosts
P 'systemctl start server-backup.service; systemctl is-failed server-backup.service'
P '/usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
P 'cat /home/ubuntu/recv.log'
