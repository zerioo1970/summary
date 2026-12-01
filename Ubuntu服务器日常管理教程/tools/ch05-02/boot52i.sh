ip link set lo up 2>/dev/null
rsyslogd -iNONE >/dev/null 2>&1; cron >/dev/null 2>&1; nginx
(cd /opt/shopapp && set -a && . /etc/shopapp.env && set +a && setsid runuser -u shopapp -- python3 app.py >/dev/null 2>&1 &)
sleep 1
exec su - ubuntu
