P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cp /mnt/job/shopapp-test.service /etc/systemd/system/
P 'systemctl daemon-reload; systemctl enable --now shopapp-test'
sleep 3
P 'systemctl is-active shopapp-test; curl -s http://127.0.0.1:8090/'
systemctl disable --now shopapp-test 2>/dev/null; rm /etc/systemd/system/shopapp-test.service
echo "# === site-backup"
install -m 755 /mnt/job/site-backup.sh /usr/local/bin/site-backup.sh
cp /mnt/job/site-backup.service /mnt/job/site-backup.timer /etc/systemd/system/
P 'systemctl daemon-reload; systemctl enable --now site-backup.timer'
P 'systemctl list-timers site-backup.timer --no-pager'
P 'systemctl start site-backup.service; echo "退出码 $?"'
P 'journalctl -u site-backup.service -n 10 --no-pager'
P 'systemctl status site-backup.service --no-pager | head -8'
P 'systemctl list-timers --no-pager | head -8'
echo "# === 练习 2 改时间"
P "sed -i 's/^OnCalendar=.*/OnCalendar=Sun *-*-* 02:30:00/' /etc/systemd/system/site-backup.timer; systemctl list-timers site-backup.timer --no-pager | head -2"
P 'systemctl daemon-reload; systemctl list-timers site-backup.timer --no-pager | head -2'
systemctl disable --now site-backup.timer 2>/dev/null
echo "# === cron 日志"
echo '* * * * * echo hi >> /tmp/cronhi.txt' | crontab -u ubuntu -
sleep 65
P 'journalctl -t CRON -n 3 --no-pager'
crontab -u ubuntu -r
