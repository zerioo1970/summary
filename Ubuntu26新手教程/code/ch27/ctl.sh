#!/bin/bash
# ctl.sh：用 case 根据第 1 个参数做不同的事
case "$1" in
    start)
        echo "启动中……"
        ;;
    stop)
        echo "停止中……"
        ;;
    status|st)
        echo "运行状态：正常"
        ;;
    *)
        echo "用法：$0 {start|stop|status}"
        exit 1
        ;;
esac
