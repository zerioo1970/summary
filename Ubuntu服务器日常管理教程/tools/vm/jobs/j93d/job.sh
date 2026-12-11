U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
echo '<p>第三版</p>' >> /home/ubuntu/release/index.html
U 'rsync -rltO --delete --itemize-changes --dry-run ~/release/ /srv/www/company/html/'
U 'rsync -rltO --delete --itemize-changes ~/release/ /srv/www/company/html/; echo "退出码 $?"'
U 'ls -l /srv/www/company/html'
U 'rsync -rltO --delete --itemize-changes ~/release/ /srv/www/company/html/; echo "退出码 $?"'
