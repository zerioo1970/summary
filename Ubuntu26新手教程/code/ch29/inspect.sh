#!/bin/bash
# inspect.sh：检查几个重要文件是否存在、是否为空，最后汇总
# 用法：./inspect.sh

# 要检查的文件放在一个数组里，以后加文件只改这里
files=(/etc/hostname /etc/hosts /etc/passwd /etc/nothere.conf)

# log：在每行前面加上时间
log() {
    echo "[$(date '+%F %T')] $*"
}

# check_file：文件存在且不为空返回 0，否则返回 1
check_file() {
    local f=$1
    if [[ ! -e $f ]]; then
        log "× $f 不存在"
        return 1
    elif [[ ! -s $f ]]; then
        log "× $f 是空的"
        return 1
    fi
    log "√ $f 正常（$(wc -l < "$f") 行）"
    return 0
}

ok=0
bad=0
for f in "${files[@]}"; do
    if check_file "$f"; then
        (( ok++ ))
    else
        (( bad++ ))
    fi
done
log "检查了 ${#files[@]} 个文件：正常 $ok 个，有问题 $bad 个"
(( bad == 0 ))
