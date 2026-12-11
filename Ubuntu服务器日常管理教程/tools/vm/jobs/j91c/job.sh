P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /root
d=$(ls -1d /var/backups/server/2* | sort -r | head -1)
mkdir -p /root/bad && cp $d/* /root/bad/
P 'cd /root/bad && ls'
P 'truncate -s 100000 www.tar.gz'
P 'sha256sum -c SHA256SUMS'
P 'echo "退出码 $?"'
P 'tar -tzf www.tar.gz > /dev/null'
P 'echo "退出码 $?"'
P 'gzip -t www.tar.gz'
P 'tar -tzf etc.tar.gz | head -3'
cd /root; rm -rf /root/bad
