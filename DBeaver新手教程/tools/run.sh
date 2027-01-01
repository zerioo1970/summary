#!/bin/bash
# 用法: bash run.sh 动作文件 [SQL文件...]
# 在独立网络命名空间里：lo 上加 192.168.1.60（服务器）和 192.168.1.20（张三电脑），
# 启动 MySQL 8.4（监听 3306）、Xvfb、metacity、DBeaver，按动作文件操作并截图，最后全部关闭。
# 环境变量：GUI=0 不启动 DBeaver；NODB=1 不启动 MySQL；RAW=1 不加 192.168.1.20 源地址
D=$(cd "$(dirname "$0")" && pwd)
exec unshare -rnm --fork bash "$D/inner.sh" "$@"
