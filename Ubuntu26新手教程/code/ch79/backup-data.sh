#!/bin/bash
# 把一个数据目录备份成经过校验的 .tar.gz；只清理本脚本命名的过期备份。
set -euo pipefail

source_dir=${1:-"$HOME/lab-data"}
backup_dir=${2:-"$HOME/backups"}
keep_days=${KEEP_DAYS:-7}

if [[ ! -d $source_dir ]]; then
    printf '错误：源目录不存在：%s\n' "$source_dir" >&2
    exit 2
fi
if [[ ! $keep_days =~ ^[0-9]+$ ]]; then
    printf '错误：KEEP_DAYS 必须是非负整数\n' >&2
    exit 2
fi

source_dir=$(readlink -f -- "$source_dir")
mkdir -p -- "$backup_dir"
backup_dir=$(readlink -f -- "$backup_dir")

if [[ $source_dir == / ]]; then
    printf '错误：本练习拒绝备份整个根目录\n' >&2
    exit 2
fi
if [[ $backup_dir == "$source_dir" || $backup_dir == "$source_dir"/* ]]; then
    printf '错误：备份目录不能放在源目录里面\n' >&2
    exit 2
fi

stamp=$(date +%Y%m%d-%H%M%S)
base=$(basename -- "$source_dir")
final="$backup_dir/${base}-${stamp}.tar.gz"
tmp="$final.partial"
trap 'rm -f -- "$tmp"' EXIT

tar --create --gzip --file "$tmp" \
    --directory "$(dirname -- "$source_dir")" "$base"
tar --list --gzip --file "$tmp" >/dev/null
mv -- "$tmp" "$final"
trap - EXIT

printf '备份完成：%s\n' "$final"
printf '大小：%s\n' "$(du -h -- "$final" | cut -f1)"

find "$backup_dir" -maxdepth 1 -type f \
    -name "${base}-????????-??????.tar.gz" \
    -mtime "+$keep_days" -print -delete
