P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /root
echo "# === stop/start/restart/reload"
P 'systemctl stop nginx; echo "退出码 $?"; curl -sI http://localhost | head -1; echo "curl 退出码 $?"'
P 'curl -I http://localhost'
P 'systemctl start nginx; curl -sI http://localhost | head -1'
P 'systemctl is-active nginx'
P 'pgrep -a nginx | head -2'
P 'systemctl restart nginx; pgrep -a nginx | head -2'
P 'systemctl reload nginx; pgrep -a nginx | head -2'
echo "# === reload 坏配置"
cp /etc/nginx/sites-available/company /root/company.bak
P "sed -i 's/listen 80 default_server;/listen 80 default_server/' /etc/nginx/sites-available/company; systemctl reload nginx"
P 'systemctl is-active nginx; curl -sI http://localhost | head -1'
P 'journalctl -u nginx -n 4 --no-pager'
P 'systemctl status nginx --no-pager | head -4'
P 'systemctl restart nginx; systemctl is-active nginx; curl -sI http://localhost | head -1'
P 'cp /root/company.bak /etc/nginx/sites-available/company; nginx -t && systemctl restart nginx; systemctl is-active nginx'
echo "# === --now"
P 'systemctl disable --now nginx; systemctl is-active nginx; systemctl is-enabled nginx'
P 'systemctl enable --now nginx; systemctl is-active nginx; systemctl is-enabled nginx'
echo "# === status"
P 'systemctl status nginx --no-pager'
echo "# === 端口被占"
P 'systemctl stop nginx'
python3 -m http.server 80 --bind 0.0.0.0 >/dev/null 2>&1 &
sleep 3
P 'systemctl start nginx'
P 'systemctl status nginx --no-pager'
P 'journalctl -u nginx -n 12 --no-pager'
P 'ss -tlnp | grep ":80 "'
P 'systemctl --failed'
kill %1; sleep 1
P 'systemctl start nginx; systemctl is-active nginx; curl -sI http://localhost | head -1'
P 'systemctl --failed'
P 'systemctl stop nginx; systemctl is-active nginx; systemctl start nginx'
