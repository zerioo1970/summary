U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
U 'echo "ops ALL=(root) NOPASSWD /usr/bin/systemctl restart nginx" > /tmp/ops'
U 'sudo visudo -c -f /tmp/ops'
U 'echo "ops ALL=(root) NOPASSWD: /usr/bin/systemctl restart nginx" > /tmp/ops'
U 'sudo visudo -c -f /tmp/ops'
U 'ls /etc/netplan/'
