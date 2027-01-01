#!/bin/bash
# 创建临时登录路径，实测成功和失败检测；结束后清理凭据
set -eu
DIR=$(dirname "$MYSQL_BIN"); EDITOR="$DIR/mysql_config_editor"; HOME=/projects/sandbox/.tools/home; export HOME
LOGIN=ch46backup; PASS='Backup#46Pass'; OUT=/tmp/ch46-backups; rm -rf "$OUT"; mkdir -p "$OUT"
MYSQL_PWD='Root#2026' "$MYSQL_BIN" -uroot -h127.0.0.1 -e "DROP USER IF EXISTS 'backup46'@'127.0.0.1'; CREATE USER 'backup46'@'127.0.0.1' IDENTIFIED BY '$PASS'; GRANT SELECT,SHOW VIEW,TRIGGER,EVENT ON shop.* TO 'backup46'@'127.0.0.1'; GRANT SHOW_ROUTINE ON *.* TO 'backup46'@'127.0.0.1';"
"$EDITOR" remove --login-path="$LOGIN" >/dev/null 2>&1 || true
printf '%s\n' "$PASS" | "$EDITOR" set --login-path="$LOGIN" --host=127.0.0.1 --user=backup46 --password
printf '[登录路径清单，不显示密码]\n'; "$EDITOR" print --all
printf '\n[成功备份]\n'; MYSQLDUMP="$DIR/mysqldump" BACKUP_DIR="$OUT" LOGIN_PATH="$LOGIN" DATABASE=shop /projects/sandbox/summary/MySQL8.4新手教程/code/ch46/backup.sh
ls -l "$OUT"; cat "$OUT/backup.log"
printf '\n[错误库名触发失败]\n'; set +e; MYSQLDUMP="$DIR/mysqldump" BACKUP_DIR="$OUT" LOGIN_PATH="$LOGIN" DATABASE=missing46 /projects/sandbox/summary/MySQL8.4新手教程/code/ch46/backup.sh; CODE=$?; set -e
printf 'exit_code=%s\n' "$CODE"; tail -3 "$OUT/backup.log"; find "$OUT" -name '*.tmp' -print
printf '\n[版本]\n'; MYSQL_PWD='Root#2026' "$MYSQL_BIN" -uroot -h127.0.0.1 --table -e 'SELECT VERSION() AS version;'
"$EDITOR" remove --login-path="$LOGIN"; MYSQL_PWD='Root#2026' "$MYSQL_BIN" -uroot -h127.0.0.1 -e "DROP USER 'backup46'@'127.0.0.1';"
