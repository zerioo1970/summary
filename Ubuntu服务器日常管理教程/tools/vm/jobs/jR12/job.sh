P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'hostnamectl'
P 'timedatectl'
P 'timedatectl list-timezones | grep -i shanghai'
P 'timedatectl list-timezones | wc -l'
P 'timedatectl set-timezone Asia/Beijing'
P 'chronyc -N authdata'
P 'systemctl list-timers "apt-daily*" --no-pager'
P 'timedatectl set-timezone Etc/UTC; timedatectl | head -4; timedatectl set-timezone Asia/Shanghai; timedatectl | sed -n 4p'
