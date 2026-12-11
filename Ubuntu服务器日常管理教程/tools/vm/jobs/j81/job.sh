P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
echo "# --- 基本信息"
P 'dpkg -l rsyslog logrotate less 2>/dev/null | tail -3'
P 'ls /var/log'
P 'ls -d /var/log/journal; journalctl --disk-usage'
P 'journalctl --list-boots --no-pager | tail -4'
echo "# --- 制造日志"
P 'systemctl restart nginx'
P 'cp /etc/nginx/sites-available/default /root/default.bak 2>/dev/null; ls /etc/nginx/sites-enabled'
P "sed -i '0,/listen 80/s/listen 80/listen 80x/' /etc/nginx/sites-enabled/* ; systemctl restart nginx"
P 'systemctl status nginx --no-pager -n 0 | head -5'
P 'journalctl -u nginx -n 8 --no-pager'
P 'journalctl -u nginx -p err -n 5 --no-pager'
P 'cp /root/default.bak /etc/nginx/sites-available/default 2>/dev/null; sed -i "s/listen 80x/listen 80/" /etc/nginx/sites-enabled/*; nginx -t && systemctl restart nginx && systemctl is-active nginx'
for i in 1 2 3; do curl -s -o /dev/null http://127.0.0.1/ ; curl -s -o /dev/null http://127.0.0.1/nosuch.html; done
P 'ssh -o BatchMode=yes -o StrictHostKeyChecking=no hacker@127.0.0.1 true'
P 'logger -t shop-backup "备份完成 3 个文件"'
P 'logger -t shop-backup -p user.err "备份失败：目标磁盘已满"'
sleep 1
echo "# --- 筛选"
P 'journalctl -t shop-backup --no-pager'
P 'journalctl -t shop-backup -o cat --no-pager'
P 'journalctl --since "10 min ago" -u ssh --no-pager | tail -4'
P 'journalctl -b -p err --no-pager | tail -8'
P 'journalctl -b -p warning --no-pager | wc -l'
P 'journalctl -b -1 -n 3 --no-pager'
P 'journalctl -k -n 5 --no-pager'
P 'journalctl -u nginx -r -n 3 --no-pager'
P 'journalctl -u nginx --since today --no-pager | head -3'
P 'journalctl -u nonexist.service --no-pager'
echo "# --- 跟踪"
( sleep 3; logger -t demo "第一条"; sleep 1; logger -t demo "第二条" ) &
P 'timeout 6 journalctl -f -t demo -n 0'
echo "# --- 文件日志"
P 'ls -l /var/log/nginx'
P 'tail -3 /var/log/nginx/access.log'
P 'tail -2 /var/log/nginx/error.log'
P 'grep -c " 404 " /var/log/nginx/access.log'
P 'tail -3 /var/log/auth.log 2>/dev/null || echo no auth.log'
P 'grep "Invalid user" /var/log/auth.log | tail -2'
P 'tail -2 /var/log/syslog'
P 'ls -l /var/log/syslog* /var/log/auth.log* 2>/dev/null'
echo "# --- logrotate"
P 'cat /etc/logrotate.d/nginx'
P 'systemctl list-timers logrotate.timer --no-pager'
P 'logrotate -d /etc/logrotate.d/nginx 2>&1 | head -30'
P 'logrotate -f /etc/logrotate.d/nginx; ls -l /var/log/nginx'
P 'logrotate -f /etc/logrotate.d/nginx; ls -l /var/log/nginx'
P 'zcat /var/log/nginx/access.log.2.gz | head -2'
P 'zgrep -c " 404 " /var/log/nginx/access.log.2.gz'
P 'head -20 /etc/logrotate.conf'
echo "# --- journald 上限"
P 'grep -E "^#?(Storage|SystemMaxUse|SystemKeepFree|MaxRetentionSec)" /etc/systemd/journald.conf'
P 'mkdir -p /etc/systemd/journald.conf.d'
P 'printf "[Journal]\nSystemMaxUse=200M\n" > /etc/systemd/journald.conf.d/size.conf; cat /etc/systemd/journald.conf.d/size.conf'
P 'systemctl restart systemd-journald'
P 'journalctl -u systemd-journald -n 3 --no-pager'
P 'journalctl --disk-usage'
P 'journalctl --vacuum-time=7d'
P 'systemd-analyze cat-config systemd/journald.conf | grep -v "^#" | grep -v "^$"'
