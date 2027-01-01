#!/bin/bash
# 第 46 章演示服务：每 5 秒输出一次心跳；参数 fail 时故意退出 1。
set -u
mode=${1:-normal}
echo "worker 启动：PID=$$，模式=$mode"
if [[ $mode == fail ]]; then
    echo "演示失败：退出码 1" >&2
    exit 1
fi
trap 'echo "worker 收到 TERM，正常退出"; exit 0' TERM INT
while true; do
    echo "$(date '+%F %T') worker 正常"
    sleep 5 &
    wait $!
done
