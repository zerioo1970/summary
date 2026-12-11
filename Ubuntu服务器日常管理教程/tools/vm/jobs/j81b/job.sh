P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
cd /home/ubuntu
for i in 1 2 3 4 5; do DEBIAN_FRONTEND=noninteractive apt-get install -y -q rsyslog logrotate >/root/apt.log 2>&1 && break; sleep 3; done
P 'dpkg -l rsyslog logrotate | tail -2'
P 'systemctl is-active rsyslog'
P 'ls /var/log'
for i in 1 2 3; do curl -s -o /dev/null http://127.0.0.1/ ; curl -s -o /dev/null http://127.0.0.1/nosuch.html; done
P 'ssh -o BatchMode=yes -o StrictHostKeyChecking=no hacker@127.0.0.1 true'
su - ubuntu -c 'echo Abc12345 | sudo -S -p "" ls /root >/dev/null'
logger -t shop-backup "备份完成 3 个文件"
sleep 2
P 'ls -l /var/log/syslog /var/log/auth.log /var/log/kern.log'
P 'tail -3 /var/log/syslog'
P 'grep "Invalid user" /var/log/auth.log'
P 'grep "sudo:" /var/log/auth.log | tail -3'
P 'grep shop-backup /var/log/syslog'
P 'cat /etc/logrotate.d/rsyslog | head -20'
P 'systemctl list-timers logrotate.timer --no-pager'
P 'grep -v "^#" /etc/logrotate.conf | grep -v "^$"'
P 'logrotate -d /etc/logrotate.d/nginx 2>&1 | head -25'
P 'logrotate -f /etc/logrotate.d/nginx; ls -l /var/log/nginx'
curl -s -o /dev/null http://127.0.0.1/nosuch2.html
P 'logrotate -f /etc/logrotate.d/nginx; ls -l /var/log/nginx'
P 'zcat /var/log/nginx/access.log.2.gz | head -2'
P 'zgrep -c " 404 " /var/log/nginx/access.log.2.gz'
P 'cat /var/log/nginx/access.log.1'
P 'grep nginx /var/lib/logrotate/status'
echo "# --- 普通用户能看什么"
U 'id'
U 'journalctl -u nginx -n 2 --no-pager'
U 'tail -1 /var/log/auth.log'
useradd -m tester
P 'su - tester -c "journalctl -u nginx -n 2 --no-pager"'
P 'su - tester -c "tail -1 /var/log/auth.log"'
echo "# --- 更多筛选"
P 'journalctl -u nginx --since "2026-12-11 16:00" --until "2026-12-11 16:30" --no-pager | tail -2'
P 'journalctl -u ssh -g "Invalid user" --no-pager'
P 'journalctl -u nginx -n 2 -o short-iso --no-pager'
P 'journalctl -t sudo -n 2 --no-pager'
P 'journalctl -u nginx -n 3 -o verbose --no-pager | head -25'
P 'journalctl -b -1 -u nginx --no-pager | tail -2'
