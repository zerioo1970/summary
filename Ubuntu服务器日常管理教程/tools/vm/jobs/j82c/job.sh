P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
P 'df --output=pcent /data'
P "df --output=pcent /data | tail -1 | tr -d ' %'"
P 'mountpoint /data; echo $?'
P 'mountpoint /srv; echo $?'
P "free | awk '/^Mem:/ {printf \"%d\", (\$2 - \$7) * 100 / \$2}'; echo"
P 'systemctl is-active nginx'
P 'systemctl is-active --quiet nginx; echo $?'
P "curl -s -o /dev/null -w '%{http_code}' --max-time 10 http://127.0.0.1/; echo"
U "echo 'SERVICES=\"nginx ssh fail2ban\"' | sudo -S -p '' true <<< Abc12345; echo ok"
P "echo 'X=1' | tee -a /tmp/t.conf; cat /tmp/t.conf"
P 'journalctl -t health-check -p err --since today --no-pager | tail -3'
