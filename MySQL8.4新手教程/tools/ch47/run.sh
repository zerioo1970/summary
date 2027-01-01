#!/bin/bash
# 实测维护查询和 KILL 长查询
set -u
M="$MYSQL_BIN"; H=(-uroot -pRoot#2026 -h127.0.0.1)
printf '[维护检查]\n'; "$M" "${H[@]}" --table -e 'SOURCE /projects/sandbox/summary/MySQL8.4新手教程/code/ch47/check.sql'
printf '\n[启动并找到长查询]\n'
"$M" "${H[@]}" -e "SELECT SLEEP(30) AS should_be_killed" > /tmp/ch47-sleep.out 2>&1 & CLIENT=$!
sleep 1
"$M" "${H[@]}" --table -e "SELECT ID,USER,HOST,DB,COMMAND,TIME,STATE,LEFT(INFO,50) INFO FROM information_schema.PROCESSLIST WHERE INFO LIKE 'SELECT SLEEP(30)%';"
ID=$("$M" "${H[@]}" -Nse "SELECT ID FROM information_schema.PROCESSLIST WHERE INFO LIKE 'SELECT SLEEP(30)%' LIMIT 1")
printf 'kill_connection_id=%s\n' "$ID"; "$M" "${H[@]}" -e "KILL QUERY $ID"; wait "$CLIENT" || true
printf '[被终止客户端输出]\n'; cat /tmp/ch47-sleep.out
printf '\n[错误日志尾部]\n'; tail -8 /projects/sandbox/.tools/run/error.log
