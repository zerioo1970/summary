P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
cd /root
echo "# === 服务反复重启"
cat > /etc/systemd/system/shopapp.service <<'X'
[Unit]
Description=Shop app (demo)

[Service]
ExecStart=/usr/bin/python3 /opt/shopapp/app.py
Restart=always
RestartSec=1

[Install]
WantedBy=multi-user.target
X
mkdir -p /opt/shopapp; echo 'import os; open(os.environ.get("CONF","/etc/shopapp.conf")).read()' > /opt/shopapp/app.py
systemctl daemon-reload
P 'systemctl start shopapp'
sleep 8
P 'systemctl status shopapp --no-pager | head -12'
P 'journalctl -u shopapp -n 12 --no-pager'
P 'journalctl -u shopapp --no-pager | grep -m3 -E "Error|Traceback|No such"'
P 'echo "port=8080" > /etc/shopapp.conf'
P 'systemctl restart shopapp; sleep 3; systemctl is-active shopapp'
P 'systemctl status shopapp --no-pager | head -5'
P 'systemctl reset-failed shopapp; systemctl stop shopapp'
echo "# === sudoers 写坏"
P 'cat /etc/sudoers.d/* 2>/dev/null | head -5; ls -l /etc/sudoers.d'
P 'echo "ubuntu ALL=(ALL) NOPASSWD ALL" > /etc/sudoers.d/90-bad'
U 'echo Abc12345 | sudo -S -p "" whoami'
U 'sudo -n true; echo $?'
P 'visudo -c'
P 'which pkexec || echo 没有 pkexec'
P 'passwd -S root'
P 'echo "ubuntu ALL=(ALL) NOPASSWD: ALL" > /tmp/new; visudo -c -f /tmp/new'
P 'rm /etc/sudoers.d/90-bad; visudo -c'
U 'echo Abc12345 | sudo -S -p "" whoami'
echo "# === ssh 故障"
P 'ls -ld /home/ubuntu /home/ubuntu/.ssh; ls -l /home/ubuntu/.ssh/authorized_keys'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'chmod 777 /home/ubuntu'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'journalctl -u ssh -n 3 --no-pager'
P 'chmod 750 /home/ubuntu; ls -ld /home/ubuntu'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'cp /etc/ssh/sshd_config /root/sshd_config.bak; echo "PasswordAuthentcation no" >> /etc/ssh/sshd_config'
P 'sshd -t'
P 'systemctl restart ssh; systemctl is-active ssh ssh.socket'
P 'cp /root/sshd_config.bak /etc/ssh/sshd_config; sshd -t && echo 配置没问题'
P 'systemctl stop ssh.socket ssh.service; ssh -o BatchMode=yes -o ConnectTimeout=5 ubuntu@backup01 true'
P 'systemctl start ssh.socket; ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'ufw status | head -5'
P 'ssh -o BatchMode=yes -o ConnectTimeout=5 ubuntu@10.0.2.99 true'
P 'ssh -v -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 true 2>&1 | grep -E "Connecting to|Connection established|Authenticating|Offering|Server accepts|Authenticated" '
