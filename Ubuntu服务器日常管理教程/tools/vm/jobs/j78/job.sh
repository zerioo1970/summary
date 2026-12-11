P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
# 准备：给 ubuntu 建密钥，能 ssh 到本机的 ubuntu（模拟另一台服务器 backup01）
su - ubuntu -c 'ssh-keygen -q -t ed25519 -N "" -f ~/.ssh/id_ed25519 && cat ~/.ssh/id_ed25519.pub >> ~/.ssh/authorized_keys && ssh-keyscan -q localhost >> ~/.ssh/known_hosts 2>/dev/null'
echo '127.0.0.1 backup01' >> /etc/hosts
su - ubuntu -c 'ssh-keyscan -q backup01 >> ~/.ssh/known_hosts 2>/dev/null'
mkdir -p /srv/www/shop/html/css /srv/www/shop/html/img
for i in 1 2 3; do echo "<p>page $i</p>" > /srv/www/shop/html/page$i.html; done
echo 'body{}' > /srv/www/shop/html/css/site.css
head -c 300000 /dev/urandom > /srv/www/shop/html/img/logo.png
seq 1 20000 | sed 's/^/192.168.1.10 - - GET \/index.html 200 /' > /srv/www/shop/logs/access.log
chown -R ubuntu /home/ubuntu
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
echo "# --- tar"
P 'du -sh /srv/www/shop'
U 'tar -czf ~/shop-20261211.tar.gz -C /srv/www shop'
U 'ls -lh ~/shop-20261211.tar.gz'
U 'tar -tzf ~/shop-20261211.tar.gz | head -8'
U 'tar -tzvf ~/shop-20261211.tar.gz | head -3'
U 'mkdir -p ~/restore && tar -xzf ~/shop-20261211.tar.gz -C ~/restore && ls ~/restore ~/restore/shop'
U 'tar -xzf ~/shop-20261211.tar.gz -C ~/restore shop/html/page2.html && ls -l ~/restore/shop/html/page2.html'
U 'tar -czf ~/bad.tar.gz /srv/www/shop/html'
U 'tar -tzf ~/bad.tar.gz | head -2'
U 'tar -xzf ~/shop-20261211.tar.gz -C ~/nosuchdir'
U 'tar -czf ~/logs.tar.gz -C /srv/www/shop logs && tar -cJf ~/logs.tar.xz -C /srv/www/shop logs && ls -l ~/logs.tar.* /srv/www/shop/logs/access.log'
echo "# --- zip"
U 'cd /srv/www && zip -qr ~/shop.zip shop && ls -lh ~/shop.zip'
U 'unzip -l ~/shop.zip | tail -4'
U 'unzip -q ~/shop.zip -d ~/unz && ls ~/unz/shop/html'
U 'unzip ~/shop.zip -d ~/unz | head -3'
echo "# --- rsync"
U 'rsync -av /srv/www/shop/html/ ~/mirror/'
U 'rsync -av /srv/www/shop/html/ ~/mirror/'
sleep 1; echo '<p>page 2 v2</p>' > /srv/www/shop/html/page2.html
U 'rsync -av /srv/www/shop/html/ ~/mirror/'
U 'rsync -av /srv/www/shop/html ~/mirror2/ && ls ~/mirror2'
rm -f /srv/www/shop/html/page3.html
U 'rsync -av /srv/www/shop/html/ ~/mirror/ && ls ~/mirror'
U 'rsync -av --delete --dry-run /srv/www/shop/html/ ~/mirror/'
U 'rsync -av --delete /srv/www/shop/html/ ~/mirror/ && ls ~/mirror'
U 'rsync -av --delete --dry-run /srv/www/shop/html/css ~/mirror/'
echo "# --- 到另一台服务器"
U 'scp ~/shop-20261211.tar.gz ubuntu@backup01:/tmp/'
U 'ssh ubuntu@backup01 ls -lh /tmp/shop-20261211.tar.gz'
U 'scp ubuntu@backup01:/tmp/shop-20261211.tar.gz ~/from-backup.tar.gz && ls -lh ~/from-backup.tar.gz'
U 'scp -r /srv/www/shop/html ubuntu@backup01:/tmp/html-copy && ssh backup01 ls /tmp/html-copy'
U 'rsync -avz /srv/www/shop/ ubuntu@backup01:/tmp/shop-mirror/'
U 'rsync -avz /srv/www/shop/ ubuntu@backup01:/tmp/shop-mirror/'
U 'rsync -avz --progress ~/shop-20261211.tar.gz backup01:/tmp/p.tar.gz'
U 'rsync -av /srv/www/shop/ ubuntu@backup01:/nosuch/dir/'
U 'scp ~/shop-20261211.tar.gz ubuntu@backup01:/root/'
