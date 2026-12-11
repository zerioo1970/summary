P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
id shopapp >/dev/null 2>&1 || adduser --system --group --no-create-home shopapp >/dev/null
mkdir -p /opt/shopapp; cp /mnt/job/app.py /opt/shopapp/; chown -R root:shopapp /opt/shopapp; chmod 750 /opt/shopapp; chmod 640 /opt/shopapp/app.py
cp /mnt/job/shopapp.env /etc/shopapp.env; chown root:shopapp /etc/shopapp.env; chmod 640 /etc/shopapp.env
cp /mnt/job/shopapp.service /etc/systemd/system/shopapp.service
P 'systemctl daemon-reload; echo "退出码 $?"'
P 'systemctl enable --now shopapp'
sleep 3
P 'systemctl status shopapp --no-pager'
P 'curl http://127.0.0.1:8081/'
P 'journalctl -u shopapp -n 5 --no-pager'
echo "# === 崩溃重启"
P 'systemctl show -p MainPID shopapp'
M=$(systemctl show -p MainPID --value shopapp)
P "kill -9 $M"
P 'systemctl status shopapp --no-pager | head -3'
sleep 7
P 'systemctl status shopapp --no-pager | head -3; systemctl show -p MainPID shopapp'
P 'journalctl -u shopapp -n 7 --no-pager'
P 'curl http://127.0.0.1:8081/'
P 'systemctl stop shopapp; sleep 7; systemctl is-active shopapp'
P 'systemctl start shopapp'
echo "# === 未 daemon-reload"
P 'sed -i "s/RestartSec=5/RestartSec=3/" /etc/systemd/system/shopapp.service; systemctl restart shopapp'
P 'systemctl status shopapp --no-pager | head -3'
P 'systemctl daemon-reload; systemctl restart shopapp'
sed -i "s/RestartSec=3/RestartSec=5/" /etc/systemd/system/shopapp.service; systemctl daemon-reload
echo "# === env 和 user 写错"
cp /etc/systemd/system/shopapp.service /root/s.bak
P 'sed -i "s#/etc/shopapp.env#/etc/shopap.env#" /etc/systemd/system/shopapp.service; systemctl daemon-reload; systemctl restart shopapp'
P 'journalctl -u shopapp -n 3 --no-pager'
cp /root/s.bak /etc/systemd/system/shopapp.service
P 'sed -i "s/^User=shopapp/User=shopap/" /etc/systemd/system/shopapp.service; systemctl daemon-reload; systemctl restart shopapp'
P 'journalctl -u shopapp -n 3 --no-pager'
cp /root/s.bak /etc/systemd/system/shopapp.service; systemctl daemon-reload; systemctl reset-failed shopapp; systemctl restart shopapp
echo "# === drop-in"
mkdir -p /etc/systemd/system/nginx.service.d; printf '[Service]\nRestart=on-failure\nRestartSec=5\n' > /etc/systemd/system/nginx.service.d/override.conf
P 'systemctl daemon-reload; systemctl restart nginx; systemctl cat nginx --no-pager | tail -6'
P 'systemctl status nginx --no-pager | head -5'
P 'systemctl show nginx -p Restart -p RestartUSec'
rm -rf /etc/systemd/system/nginx.service.d; systemctl daemon-reload
systemctl disable --now shopapp 2>/dev/null
