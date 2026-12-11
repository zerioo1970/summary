P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
K="-i /root/.ssh/backup_ed25519 -o BatchMode=yes"
cd /root
P 'systemctl is-active ssh.socket ssh.service'
ssh $K ubuntu@backup01 'for i in $(seq 1 40); do date +%T; sleep 1; done' > /root/sess.log 2>&1 &
sleep 3
cp /etc/ssh/sshd_config /root/sshd_config.bak
P 'echo "PasswordAuthentcation no" >> /etc/ssh/sshd_config; systemctl restart ssh'
sleep 2
P 'journalctl -u ssh -n 30 --no-pager | grep -m2 -E "Bad configuration|terminating"'
P 'systemctl status ssh --no-pager | head -4'
P 'ssh '"$K"' ubuntu@backup01 echo 登录成功'
P 'tail -2 /root/sess.log'
P 'cp /root/sshd_config.bak /etc/ssh/sshd_config'
P 'sshd -t'
P 'systemctl reset-failed ssh'
P 'systemctl restart ssh'
P 'systemctl is-active ssh.socket ssh.service'
P 'sshd -t && echo 配置没问题'
P 'ssh '"$K"' ubuntu@backup01 echo 登录成功'
sleep 3
P 'tail -2 /root/sess.log'
