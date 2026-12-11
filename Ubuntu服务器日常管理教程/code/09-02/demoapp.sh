#!/bin/bash
# /usr/local/bin/demoapp.sh：练习用的小程序
# 读不到配置文件就以 1 退出，读到了就一直运行
. /etc/demoapp.conf || exit 1
echo "demoapp 已启动，端口 $port"
exec sleep infinity
