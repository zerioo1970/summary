rm -f /home/ubuntu/logs/*; rm -f /var/log/syslog /run/rsyslogd.pid /run/crond.pid
crontab -u ubuntu /opt/t/cron-ubuntu.txt
rsyslogd -n -iNONE >/dev/null 2>&1 &
cron -f -L 15 >/dev/null 2>&1 &
sleep $(( 62 - $(date +%S) + 8 ))
kill %1 %2
echo "== logs:"; ls -l /home/ubuntu/logs/
for f in date1 date2 today today2 pwd backup; do echo "== $f"; cat /home/ubuntu/logs/$f.txt /home/ubuntu/logs/$f.log 2>/dev/null; done
echo "== env"; sort /home/ubuntu/logs/cronenv.txt
echo "== syslog"; grep -i cron /var/log/syslog | cut -c1-220
crontab -u ubuntu -r
