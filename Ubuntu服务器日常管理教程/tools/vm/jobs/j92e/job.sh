P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
systemctl disable --now shopapp 2>/dev/null; rm -f /etc/systemd/system/shopapp.service /usr/local/bin/shopapp.sh /etc/shopapp.conf; rm -rf /opt/shopapp
cat > /usr/local/bin/demoapp.sh <<'X'
#!/bin/bash
# 读不到配置文件就以 1 退出，读到了就一直运行
. /etc/demoapp.conf || exit 1
echo "demoapp 已启动，端口 $port"
exec sleep infinity
X
chmod 755 /usr/local/bin/demoapp.sh
cat > /etc/systemd/system/demoapp.service <<'X'
[Unit]
Description=Demo app

[Service]
ExecStart=/usr/local/bin/demoapp.sh
Restart=on-failure

[Install]
WantedBy=multi-user.target
X
systemctl daemon-reload
P 'systemctl start demoapp'
P 'sleep 4; systemctl status demoapp --no-pager'
P 'journalctl -u demoapp -n 9 --no-pager'
P 'journalctl -u demoapp -b --no-pager | grep -c "Scheduled restart"'
P 'systemctl show demoapp -p Restart -p RestartUSec -p NRestarts -p StartLimitBurst -p StartLimitIntervalUSec'
P 'echo "port=8080" > /etc/demoapp.conf'
P 'systemctl start demoapp'
P 'systemctl status demoapp --no-pager | head -3'
P 'systemctl reset-failed demoapp'
P 'systemctl start demoapp; sleep 1; systemctl status demoapp --no-pager'
P 'systemctl stop demoapp; systemctl reset-failed demoapp 2>/dev/null; systemctl is-active demoapp'
echo "# --- 一直 activating 的情况"
P 'sed -i "s/Restart=on-failure/Restart=on-failure\nRestartSec=5/" /etc/systemd/system/demoapp.service; systemctl daemon-reload; rm /etc/demoapp.conf; systemctl start demoapp; sleep 3; systemctl status demoapp --no-pager | head -3'
P 'sleep 8; systemctl show demoapp -p NRestarts'
systemctl stop demoapp
rm -f /etc/systemd/system/demoapp.service /usr/local/bin/demoapp.sh; systemctl daemon-reload
