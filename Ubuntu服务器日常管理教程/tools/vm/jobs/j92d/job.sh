P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'cat /etc/fstab | grep -v "^#"'
P 'echo "UUID=11111111-2222-3333-4444-555555555555 /backup2 ext4 defaults 0 2" >> /etc/fstab'
P 'mkdir -p /backup2; tail -2 /etc/fstab'
P 'mount -a'
P 'findmnt --verify 2>&1 | tail -5'
P 'systemctl daemon-reload'
