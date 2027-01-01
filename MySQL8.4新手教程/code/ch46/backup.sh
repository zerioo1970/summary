#!/bin/bash
# MySQL8.4新手教程/code/ch46/backup.sh
set -u
umask 077
MYSQLDUMP=${MYSQLDUMP:-/usr/bin/mysqldump}
BACKUP_DIR=${BACKUP_DIR:-/var/backups/mysql}
LOGIN_PATH=${LOGIN_PATH:-backup}
DATABASE=${DATABASE:-shop}
NOW=$(date +%Y%m%d_%H%M%S)
FINAL="$BACKUP_DIR/${DATABASE}_${NOW}.sql"
TEMP="$FINAL.tmp"
LOG="$BACKUP_DIR/backup.log"
mkdir -p "$BACKUP_DIR"
if "$MYSQLDUMP" --login-path="$LOGIN_PATH" --single-transaction --routines --triggers --events --no-tablespaces --databases "$DATABASE" --result-file="$TEMP" 2>>"$LOG"; then
  if ! grep -q -- '-- Dump completed on ' "$TEMP"; then
    printf '%s FAIL missing completion marker %s\n' "$(date '+%F %T')" "$TEMP" >>"$LOG"
    rm -f "$TEMP"; exit 1
  fi
  mv "$TEMP" "$FINAL"
  find "$BACKUP_DIR" -maxdepth 1 -type f -name "${DATABASE}_*.sql" -mtime +6 -delete
  printf '%s OK %s %s bytes\n' "$(date '+%F %T')" "$FINAL" "$(wc -c < "$FINAL")" >>"$LOG"
else
  CODE=$?; rm -f "$TEMP"
  printf '%s FAIL exit=%s database=%s\n' "$(date '+%F %T')" "$CODE" "$DATABASE" >>"$LOG"
  exit "$CODE"
fi
