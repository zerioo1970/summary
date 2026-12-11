P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P "sed -i 's/^\(.* backup01\)$/#\1/' /etc/hosts; grep backup01 /etc/hosts"
P "sed -i 's/^#\(.* backup01\)$/\1/' /etc/hosts; grep backup01 /etc/hosts"
cp /etc/sudoers /root/sudoers.bak
P "sed -i 's/^%sudo\tALL=(ALL:ALL) ALL/%sudo ALL=(ALL:ALL ALL/' /etc/sudoers; grep '^%sudo' /etc/sudoers"
cp /root/sudoers.bak /etc/sudoers; P 'visudo -c'
printf '[Service]\nExecStart=/bin/true\nRestart=on-failure\n' > /tmp/d.service
P "sed -i 's/^Restart=on-failure$/Restart=on-failure\nRestartSec=5/' /tmp/d.service; cat /tmp/d.service"
P 'sed --version | head -1'
