#!/bin/bash
# ~/bin/daily.sh：每天早上看一眼
echo "== 定时器";  systemctl list-timers health-check.timer server-backup.timer --no-pager | head -3
echo "== 昨晚备份"; journalctl -t server-backup --since yesterday --no-pager | tail -2
echo "== 失败的服务"; systemctl --failed --no-pager --no-legend
echo "== 昨天以来的错误"; journalctl -b -p err --since yesterday --no-pager | tail -5
echo "== 负载和内存"; uptime; free -h | head -2
echo "== 磁盘"; df -h -x tmpfs -x devtmpfs -x squashfs
