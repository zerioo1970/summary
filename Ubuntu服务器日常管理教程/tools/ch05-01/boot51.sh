# 模拟一台在运行的服务器：rsyslog、cron、nginx、shopapp，再以 ubuntu 执行命令清单
ip link set lo up 2>/dev/null
rsyslogd -iNONE >/dev/null 2>&1
cron >/dev/null 2>&1
nginx
(cd /opt/shopapp && set -a && . /etc/shopapp.env && set +a && setsid runuser -u shopapp -- python3 app.py >/dev/null 2>&1 &)
sleep 1
su - ubuntu -c "bash /opt/t/sess.sh /opt/t/${1:-c51u.txt}"
[ -n "$2" ] && bash /opt/t/rsess.sh /opt/t/$2
nginx -s quit; pkill -u shopapp python3; pkill cron; pkill rsyslogd
