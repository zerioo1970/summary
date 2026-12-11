U(){ echo "ubuntu@web01:~\$ $*"; su - ubuntu -c "$*" 2>&1; }
install -o ubuntu -g webadmin -m 664 /mnt/job/about.html /srv/www/company/html/about.html
U 'ls ~/release'
U 'rsync -rltO --delete --dry-run -v ~/release/ /srv/www/company/html/'
U 'rsync -rltO --delete ~/release/ /srv/www/company/html/; echo "退出码 $?"'
U 'ls -l /srv/www/company/html'
U 'curl -s -o /dev/null -w "%{http_code}\n" -H "Host: company.local" http://127.0.0.1/contact.html'
U 'curl -s -o /dev/null -w "%{http_code}\n" -H "Host: company.local" http://127.0.0.1/about.html'
