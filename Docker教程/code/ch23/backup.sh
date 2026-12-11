#!/bin/bash
# code/ch23/backup.sh：备份价格系统的数据库（BACKUP DATABASE），保留最近 7 份
set -e
cd ~/price-system
BK=~/backup
mkdir -p $BK
NAME=PriceDemo-$(date +%Y%m%d-%H%M%S).bak
. ./.env
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" -b \
  -Q "BACKUP DATABASE PriceDemo TO DISK = N'/var/opt/mssql/data/backup.bak' WITH INIT, COMPRESSION"
docker compose cp sqlserver:/var/opt/mssql/data/backup.bak $BK/$NAME
docker compose exec -T sqlserver rm /var/opt/mssql/data/backup.bak
ls -1t $BK/PriceDemo-*-*.bak | tail -n +8 | xargs -r rm --
echo "备份完成：$BK/$NAME"
