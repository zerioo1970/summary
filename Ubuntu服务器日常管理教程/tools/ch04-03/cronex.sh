rm -f /home/ubuntu/logs/*
crontab -u ubuntu /opt/t/cron-ex.txt
echo "--- crontab -l"; crontab -u ubuntu -l
cron -f >/dev/null 2>&1 &
sleep $(( 62 - $(date +%S) + 5 ))
echo "--- not running:"; cat /home/ubuntu/logs/health.log
(cd /opt/shopapp && set -a && . /etc/shopapp.env && set +a && runuser -u shopapp -- python3 app.py >/dev/null 2>&1 &)
sleep $(( 62 - $(date +%S) + 5 ))
echo "--- running:"; cat /home/ubuntu/logs/health.log
kill %1; pkill -u shopapp python3
crontab -u ubuntu -r
TZ=Asia/Shanghai systemd-analyze calendar --iterations=2 'Sun *-*-* 02:30:00'
