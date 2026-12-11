P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
cd /root
P 'sudo --version | head -1; ls -l /usr/bin/sudo; readlink -f /usr/bin/sudo'
P 'grep -v "^#" /etc/sudoers | grep -v "^$"'
mv /etc/sudoers.d/90-cloud-init-users /root/
U 'echo Abc12345 | sudo -S -p "" whoami'
P 'echo "ubuntu ALL=(ALL) NOPASSWD ALL" > /etc/sudoers.d/90-bad'
U 'echo Abc12345 | sudo -S -p "" whoami'
rm /etc/sudoers.d/90-bad
cp /etc/sudoers /root/sudoers.bak
P 'sed -i "s/^%sudo\tALL=(ALL:ALL) ALL/%sudo ALL=(ALL:ALL ALL/" /etc/sudoers; grep "^%sudo" /etc/sudoers'
U 'echo Abc12345 | sudo -S -p "" whoami; echo "退出码 $?"'
P 'visudo -c'
cp /root/sudoers.bak /etc/sudoers
P 'cp /etc/sudoers /tmp/s; echo "%sudo ALL=(ALL:ALL ALL" >> /tmp/s; visudo -c -f /tmp/s'
mv /root/90-cloud-init-users /etc/sudoers.d/
echo "# === 启动次数限制"
cat > /usr/local/bin/shopapp.sh <<'X'
#!/bin/bash
# 读不到配置文件就以 1 退出，读到了就一直运行
. /etc/shopapp.conf || exit 1
echo "shopapp 已启动，端口 $port"
exec sleep infinity
X
chmod 755 /usr/local/bin/shopapp.sh; rm -f /etc/shopapp.conf
cat > /etc/systemd/system/shopapp.service <<'X'
[Unit]
Description=Shop app (demo)

[Service]
ExecStart=/usr/local/bin/shopapp.sh
Restart=on-failure

[Install]
WantedBy=multi-user.target
X
systemctl daemon-reload
P 'cat /etc/systemd/system/shopapp.service'
P 'systemctl start shopapp; sleep 4; systemctl status shopapp --no-pager | head -8'
P 'journalctl -u shopapp -n 8 --no-pager'
P 'journalctl -u shopapp --no-pager | grep -c "Scheduled restart"'
P 'systemctl show shopapp -p NRestarts -p Restart -p RestartUSec'
P 'systemctl show shopapp -p StartLimitBurst -p StartLimitIntervalUSec'
P 'systemctl start shopapp'
P 'echo "port=8080" > /etc/shopapp.conf'
P 'systemctl start shopapp; systemctl status shopapp --no-pager | head -5'
P 'systemctl reset-failed shopapp; systemctl start shopapp; sleep 1; systemctl status shopapp --no-pager | head -10'
systemctl stop shopapp; systemctl disable shopapp 2>/dev/null
echo "# === sshd_config 写错时的现有会话和新连接"
P 'systemctl is-active ssh.socket ssh.service'
cp /etc/ssh/sshd_config /root/sshd_config.bak
P 'echo "PasswordAuthentcation no" >> /etc/ssh/sshd_config; systemctl restart ssh'
P 'systemctl is-active ssh.socket ssh.service'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'journalctl -u ssh -n 4 --no-pager'
P 'cp /root/sshd_config.bak /etc/ssh/sshd_config; systemctl restart ssh; sshd -t && echo 配置没问题'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
P 'ls -ld /run/sshd'
