#!/bin/bash
# reload.sh：收到 HUP 时重新读取配置，不退出
config=~/ch41/app.conf
load() {
    source "$config"
    echo "[$(date +%T)] 已读取：message=$message"
}
trap load HUP
load
while true; do sleep 1; done
