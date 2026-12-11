P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
export DEBIAN_FRONTEND=noninteractive
P 'apt list --upgradable 2>/dev/null | grep -c security'
P 'timeout 85 apt-get -y -q upgrade 2>&1 | grep -E "upgraded|newly installed" ; echo "退出码 ${PIPESTATUS[0]}"'
P 'apt list --upgradable 2>/dev/null | grep -c security'
P 'ls /var/run/reboot-required 2>&1'
