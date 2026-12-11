#!/bin/bash
# /usr/local/bin/server-backup.sh
# 每天备份网站、配置文件和软件清单：先存到本机 /var/backups/server/日期时间/，
# 再用 rsync 复制到备份服务器。本机保留最近 7 份，备份服务器保留最近 30 份。
# 由 server-backup.timer 每天凌晨执行，以 root 身份运行。
set -euo pipefail

LOCAL=/var/backups/server                  # 本机存放备份的目录
REMOTE=ubuntu@backup01                     # 备份服务器（用户@主机）
REMOTE_DIR=/backup/web01                   # 备份服务器上的目录，每台服务器一个
KEY=/root/.ssh/backup_ed25519              # 专门用来备份的密钥
KEEP_LOCAL=7
KEEP_REMOTE=30

stamp=$(date +%Y%m%d-%H%M%S)
dir="$LOCAL/$stamp"
mkdir -p "$dir"
logger -t server-backup "开始备份到 $dir"

# 1. 网站：/srv/www/shop（-C 先进入 /srv/www，包里的路径从 shop/ 开始，第 7-8 章）
tar -czf "$dir/www.tar.gz" -C /srv/www shop

# 2. 配置文件：整个 /etc
tar -czf "$dir/etc.tar.gz" -C / etc

# 3. 软件清单：重装系统后照着这个清单把软件装回来
apt-mark showmanual > "$dir/packages.txt"

# 4. 每个文件的校验值，恢复前用 sha256sum -c 检查文件有没有损坏
(cd "$dir" && sha256sum www.tar.gz etc.tar.gz packages.txt > SHA256SUMS)

# 5. 本机只保留最近 KEEP_LOCAL 份：按名字（就是时间）从新到旧排，跳过前 N 个，其余删除
ls -1d "$LOCAL"/2* | sort -r | tail -n +$((KEEP_LOCAL + 1)) | xargs -r rm -rf

# 6. 复制到备份服务器。不加 --delete：本机误删了，备份服务器上的还在
SSH="ssh -i $KEY -o BatchMode=yes"
rsync -a -e "$SSH" "$dir" "$REMOTE:$REMOTE_DIR/"

# 7. 备份服务器上只保留最近 KEEP_REMOTE 份
$SSH "$REMOTE" "ls -1d $REMOTE_DIR/2* | sort -r | tail -n +$((KEEP_REMOTE + 1)) | xargs -r rm -rf"

size=$(du -sh "$dir" | cut -f1)
logger -t server-backup "备份完成：$stamp，大小 $size，已复制到 $REMOTE:$REMOTE_DIR"
