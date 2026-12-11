P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
echo "# --- 练习1"
P "sed -i 's/listen 80 default_server;/listen 80 default_server/' /etc/nginx/sites-enabled/default"
P 'systemctl restart nginx'
P 'journalctl -u nginx --since "5 min ago" -p err --no-pager'
P 'journalctl -u nginx --since "5 min ago" -n 6 --no-pager'
P 'journalctl -xeu nginx --no-pager | tail -12'
P "sed -i 's/listen 80 default_server$/listen 80 default_server;/' /etc/nginx/sites-enabled/default"
P 'nginx -t && systemctl restart nginx && systemctl is-active nginx'
P 'journalctl -u ssh -b -g "Invalid user" --no-pager'
echo "# --- 练习2"
P 'ls -ld /srv/www /data/www /data/www/shop /data/www/shop/logs; ls -l /srv/www/shop/logs'
cat > /etc/logrotate.d/shop <<'X'
/srv/www/shop/logs/*.log {
    daily
    rotate 7
    compress
    delaycompress
    missingok
    notifempty
    copytruncate
}
X
P 'cat /etc/logrotate.d/shop'
P 'logrotate -d /etc/logrotate.d/shop 2>&1 | tail -12'
P 'logrotate -f /etc/logrotate.d/shop; ls -l /srv/www/shop/logs'
P 'chmod 775 /data/www/shop/logs; logrotate -f /etc/logrotate.d/shop; ls -l /srv/www/shop/logs'
P 'chmod 755 /data/www/shop/logs'
echo "hello" >> /srv/www/shop/logs/access.log
P 'logrotate -f /etc/logrotate.d/shop; ls -l /srv/www/shop/logs'
P 'logrotate -d /etc/logrotate.d/shop 2>&1 | grep -E "considering|rotating|not need" '
P 'cat /var/lib/logrotate/status | grep shop'
P 'logrotate -d /etc/logrotate.d/shopp'
