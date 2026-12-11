id ubuntu >/dev/null 2>&1 || useradd -m -s /bin/bash -u 1000 -G sudo ubuntu
id zhangsan >/dev/null 2>&1 || useradd -m -s /bin/bash -u 1001 zhangsan
getent group webadmin >/dev/null || groupadd -g 1004 webadmin
id shopapp >/dev/null 2>&1 || adduser --system --group --no-create-home shopapp >/dev/null
ln -sf /usr/share/zoneinfo/Asia/Shanghai /etc/localtime; echo Asia/Shanghai > /etc/timezone
mkdir -p /srv/www/shop/html /srv/www/shop/logs /home/ubuntu/logs /home/ubuntu/scripts
echo '<h1>Shop</h1>' > /srv/www/shop/html/index.html
cp /opt/t/app/shopapp.service /etc/systemd/system/ 2>/dev/null
printf 'APP_ENV=production\nAPP_PORT=8081\nDB_PASSWORD=Shop2026pass\n' > /etc/shopapp.env
echo done
