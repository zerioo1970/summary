P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'systemctl --failed --no-pager'
P "journalctl -b --no-pager | grep -i -E 'backup|11111111' | head -6"
P 'systemd-analyze 2>/dev/null | head -2'
P 'findmnt /data'
P 'sudo cp /root/fstab.good /etc/fstab'
P 'sudo systemctl daemon-reload'
P sudo findmnt --verify
