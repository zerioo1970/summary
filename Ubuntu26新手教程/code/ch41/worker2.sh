#!/bin/bash
set -u
log=~/ch41/worker2.log
tmp=~/ch41/worker2.tmp
cleaned=0
cleanup() {
    local rc=$1
    if (( cleaned == 0 )); then
        rm -f "$tmp"
        echo "已清理" >> "$log"
        cleaned=1
    fi
    trap - EXIT
    exit "$rc"
}
trap 'cleanup 0' TERM
trap 'cleanup 130' INT
trap 'cleanup $?' EXIT
: > "$log"
touch "$tmp"
while true; do sleep 1; done
