U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
mkdir -p /home/ubuntu/bin; cp /mnt/job/daily.sh /home/ubuntu/bin/; chown -R ubuntu /home/ubuntu/bin
U 'chmod +x ~/bin/daily.sh'
U 'daily.sh'
U 'systemctl --failed'
U 'last -n 3'
U 'getent group sudo webadmin'
U 'echo Abc12345 | sudo -S -p "" tail -3 /var/log/unattended-upgrades/unattended-upgrades.log'
