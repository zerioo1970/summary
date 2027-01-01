#!/bin/bash
# 生成只读巡检报告，不修复、不删除、不安装软件。
set -u

out_dir=${1:-"$HOME/inspection"}
mkdir -p -- "$out_dir"
out_dir=$(readlink -f -- "$out_dir")
out="$out_dir/inspect-$(date +%Y%m%d-%H%M%S).txt"

{
    printf '=== 基本信息 ===\n'
    printf 'time: %s\n' "$(date --iso-8601=seconds)"
    if command -v hostname >/dev/null; then
        printf 'host: %s\n' "$(hostname)"
    else
        printf 'host: %s\n' "$(uname -n)"
    fi
    . /etc/os-release
    printf 'os: %s\n' "$PRETTY_NAME"
    printf 'kernel: %s\n' "$(uname -r)"
    uptime

    printf '\n=== 文件系统容量 ===\n'
    df -hT -x tmpfs -x devtmpfs

    printf '\n=== inode ===\n'
    df -hi -x tmpfs -x devtmpfs

    printf '\n=== 内存 ===\n'
    free -h

    printf '\n=== 失败的 systemd unit ===\n'
    if command -v systemctl >/dev/null && systemctl --quiet is-system-running 2>/dev/null; then
        systemctl --failed --no-legend --no-pager || true
    else
        printf 'systemd PID 1 不可用，跳过。\n'
    fi

    printf '\n=== 可升级软件包数量 ===\n'
    if command -v apt >/dev/null; then
        count=$(apt list --upgradable 2>/dev/null | tail -n +2 | wc -l)
        printf '%s\n' "$count"
    else
        printf 'apt 不可用，跳过。\n'
    fi

    printf '\n=== 最近高优先级日志 ===\n'
    if command -v journalctl >/dev/null; then
        journalctl -p err -n 20 --no-pager 2>&1 || true
    else
        printf 'journalctl 不可用，跳过。\n'
    fi
} >"$out"

printf '巡检报告：%s\n' "$out"
