#!/bin/bash
# ~/scripts/worker.sh：模拟一个"正在处理数据"的程序，收到 TERM 时先收尾再退出
tmp=/home/ubuntu/logs/worker.tmp
cleanup() {
    echo "$(date +%T) 收到 TERM，删除临时文件后退出" >> /home/ubuntu/logs/worker.log
    rm -f "$tmp"
    exit 0
}
trap cleanup TERM

echo "$(date +%T) 启动，PID $$" >> /home/ubuntu/logs/worker.log
while true; do
    date +%T >> "$tmp"      # 不停地往临时文件里写
    sleep 1
done
