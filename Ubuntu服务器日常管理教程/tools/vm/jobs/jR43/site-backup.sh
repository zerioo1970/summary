#!/bin/bash
# /usr/local/bin/site-backup.sh：把网站目录打包到 /var/backups/site，只保留最近 7 份
set -euo pipefail

dest=/var/backups/site
stamp=$(date +%Y%m%d-%H%M%S)

mkdir -p "$dest"
tar -czf "$dest/shop-$stamp.tar.gz" -C /srv/www shop
echo "备份完成：$dest/shop-$stamp.tar.gz"

# 按时间从新到旧列出，跳过前 7 个，其余删除
ls -1t "$dest"/shop-*.tar.gz | tail -n +8 | xargs -r rm -v
