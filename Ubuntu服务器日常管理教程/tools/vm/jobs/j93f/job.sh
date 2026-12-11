P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
export DEBIAN_FRONTEND=noninteractive
P 'apt list --upgradable 2>/dev/null'
P 'cat /var/run/reboot-required.pkgs'
P 'apt-get -s upgrade | grep -A3 "kept back\|deferred"'
P 'uname -r'
