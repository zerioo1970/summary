#!/bin/bash
# args.sh：函数里的 $1 和脚本的 $1 不是一回事
show() {
    echo "函数收到 $# 个参数，第 1 个是 $1"
}
echo "脚本收到 $# 个参数，第 1 个是 $1"
show 苹果 香蕉
show "$@"
