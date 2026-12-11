P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
P 'ls -l /etc/nginx/sites-enabled/'
P 'diff /etc/nginx/sites-enabled/default /etc/nginx/sites-available/default && echo same'
rm /etc/nginx/sites-enabled/default; ln -s /etc/nginx/sites-available/default /etc/nginx/sites-enabled/default
P 'ls -l /etc/nginx/sites-enabled/'
echo "# --- sed 在链接上"
P 'sed -i "s/listen 80 default_server;/listen 80 default_server;/" /etc/nginx/sites-enabled/default; ls -l /etc/nginx/sites-enabled/'
rm /etc/nginx/sites-enabled/default; ln -s /etc/nginx/sites-available/default /etc/nginx/sites-enabled/default
P 'ls -l /etc/nginx/sites-enabled/'
P 'cp /etc/nginx/sites-available/default /root/default.bak'
P "sed -i '0,/listen 80/s/listen 80/listen 80x/' /etc/nginx/sites-available/default; systemctl restart nginx"
P 'journalctl -u nginx -n 4 --no-pager'
P 'cp /root/default.bak /etc/nginx/sites-available/default; nginx -t && systemctl restart nginx && systemctl is-active nginx'
echo "# --- 练习1"
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
U 'logger -t myjob "任务开始"'
U 'logger -t myjob -p user.warning "磁盘使用 85%"'
U 'logger -t myjob -p user.err "备份失败"'
sleep 1
U 'journalctl -t myjob -b --no-pager'
U 'journalctl -t myjob -b -p warning --no-pager'
U 'journalctl -t myjob -b -p err -o short-iso --no-pager'
U 'grep myjob /var/log/syslog'
U 'journalctl -t myjob -b -o verbose --no-pager | grep -E "PRIORITY|SYSLOG_IDENTIFIER|MESSAGE="'
