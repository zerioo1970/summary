#!/bin/bash
# worker.sh：每秒记一行，收到 TERM/INT 时先清理再退出
set -u
log=~/ch41/worker.log
tmp=~/ch41/worker.tmp
cleanup() {
    echo "[$(date +%T)] 收到信号，清理临时文件" >> "$log"
    rm -f "$tmp"
    exit 0
}
trap cleanup TERM INT
trap 'echo "[$(date +%T)] 正常结束" >> "$log"' EXIT
: > "$log"
touch "$tmp"
echo "[$(date +%T)] 启动，PID $$" >> "$log"
while true; do
    echo "[$(date +%T)] 工作中" >> "$log"
    sleep 1
done
