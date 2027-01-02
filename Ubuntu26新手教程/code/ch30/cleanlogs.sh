#!/bin/bash
# cleanlogs.sh：删除指定目录里超过 N 天的 .log 文件
# 用法：./cleanlogs.sh 目录 [天数，默认 30] [--yes]
#       不加 --yes 只列出会删除的文件，不真正删除
set -euo pipefail

log() { echo "[$(date '+%F %T')] $*"; }
die() { log "错误：$*" >&2; exit 1; }

# 1. 取参数，没给的用默认值（set -u 下不能直接用 $1）
dir=${1:-}
days=${2:-30}
confirm=${3:-}

# 2. 检查参数，不对就停下
[[ -n $dir ]] || die "用法：$0 目录 [天数] [--yes]"
[[ -d $dir ]] || die "目录不存在：$dir"
[[ $days =~ ^[0-9]+$ ]] || die "天数必须是整数：$days"
dir=$(realpath "$dir")
case "$dir" in
    /|/bin|/boot|/etc|/home|/usr|/var) die "拒绝处理系统目录：$dir" ;;
esac

# 3. 找出要删的文件，存进数组
mapfile -t old < <(find "$dir" -type f -name '*.log' -mtime +"$days")
log "在 $dir 里找到 ${#old[@]} 个超过 $days 天的 .log 文件"
(( ${#old[@]} > 0 )) || exit 0
printf '  %s\n' "${old[@]}"

# 4. 加了 --yes 才真正删除
if [[ $confirm == --yes ]]; then
    rm -f -- "${old[@]}"
    log "已删除 ${#old[@]} 个文件"
else
    log "这是预览，没有删除。确认无误后加 --yes 再运行一次"
fi
