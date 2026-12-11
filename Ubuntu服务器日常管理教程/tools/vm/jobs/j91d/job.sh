P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'last=$(ls -1d /var/backups/server/2* | sort -r | head -1); echo $last'
P 'tar -tzf $last/etc.tar.gz | grep sshd_config'
P 'mkdir -p /root/check; tar -xzf $last/etc.tar.gz -C /root/check etc/ssh/sshd_config'
P 'find /root/check -type f'
P 'diff /root/check/etc/ssh/sshd_config /etc/ssh/sshd_config && echo 一样'
P 'tar -xzf $last/etc.tar.gz -C /root/check /etc/ssh/sshd_config'
P 'su - ubuntu -c "bash -n /usr/local/bin/server-backup.sh"'
P 'bash -n /usr/local/bin/server-backup.sh && echo 语法没问题'
rm -rf /root/check
