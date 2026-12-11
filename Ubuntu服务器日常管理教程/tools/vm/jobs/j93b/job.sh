P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
cd /root
install -m 755 /mnt/job/golive-check.sh /usr/local/bin/golive-check.sh
echo "# === 网站再看一次"
P 'curl -s -H "Host: company.local" http://127.0.0.1/'
P 'curl -s -o /dev/null -w "%{http_code}\n" -H "Host: company.local" http://127.0.0.1/css/site.css'
echo "# === root 登录"
P 'printf "PermitRootLogin no\n" > /etc/ssh/sshd_config.d/10-hardening.conf; cat /etc/ssh/sshd_config.d/10-hardening.conf'
P 'sshd -t && echo 配置没问题'
P 'sshd -T | grep -E "^(passwordauthentication|permitrootlogin) "'
P 'systemctl restart ssh; systemctl is-active ssh'
P 'ssh -i /root/.ssh/backup_ed25519 -o BatchMode=yes ubuntu@backup01 echo 登录成功'
echo "# === 顺序试验"
P 'printf "PermitRootLogin yes\n" > /etc/ssh/sshd_config.d/99-test.conf; sshd -T | grep "^permitrootlogin "'
P 'rm /etc/ssh/sshd_config.d/99-test.conf'
echo "# === 发布更新（练习 1）"
mkdir -p /home/ubuntu/release; cp -r /mnt/job/site/* /home/ubuntu/release/; rm /home/ubuntu/release/about.html
cat > /home/ubuntu/release/contact.html <<'X'
<!DOCTYPE html>
<html lang="zh-CN"><head><meta charset="utf-8"><title>联系我们</title></head>
<body><h1>联系我们</h1><p>电话：010-12345678</p></body></html>
X
chown -R ubuntu:ubuntu /home/ubuntu/release
U 'ls ~/release'
U 'id -nG'
U 'rsync -av --delete --dry-run ~/release/ /srv/www/company/html/'
U 'rsync -av --delete ~/release/ /srv/www/company/html/'
P 'ls -l /srv/www/company/html'
P 'curl -s -o /dev/null -w "%{http_code}\n" -H "Host: company.local" http://127.0.0.1/contact.html'
P 'curl -s -o /dev/null -w "%{http_code}\n" -H "Host: company.local" http://127.0.0.1/about.html'
echo "# === 练习 2"
P 'systemctl stop fail2ban; golive-check.sh company.local | grep -E "❌|结果"'
P 'systemctl start fail2ban; sleep 3; golive-check.sh company.local | grep -E "fail2ban|结果"'
echo "# === 全部"
P 'golive-check.sh company.local; echo "退出码 $?"'
