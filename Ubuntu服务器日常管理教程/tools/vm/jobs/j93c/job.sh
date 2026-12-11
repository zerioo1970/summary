P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
P 'chown -R root:webadmin /srv/www/company/html; chmod -R g+w /srv/www/company/html'
P 'find /srv/www/company/html -type d -exec chmod g+s {} +; ls -ld /srv/www/company/html /srv/www/company/html/css'
echo '<p>新版本</p>' >> /home/ubuntu/release/index.html
U 'rsync -rlt --delete --itemize-changes --dry-run ~/release/ /srv/www/company/html/'
U 'rsync -rlt --delete --itemize-changes ~/release/ /srv/www/company/html/; echo "退出码 $?"'
P 'ls -l /srv/www/company/html'
P 'curl -s -H "Host: company.local" http://127.0.0.1/ | tail -3'
echo "x" >> /home/ubuntu/release/contact.html
U 'rsync -rlt --delete --itemize-changes ~/release/ /srv/www/company/html/; echo "退出码 $?"'
P 'ls -l /srv/www/company/html/contact.html'
