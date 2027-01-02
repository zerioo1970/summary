#!/bin/bash
# 在未挂载的 8 MiB ext4 镜像中安全复现块耗尽；不触碰真实文件系统。
set -euo pipefail

work=$(mktemp -d /tmp/ch80-disk.XXXXXX)
trap 'rm -rf -- "$work"' EXIT
img=$work/full.img
blob=$work/blob.bin

truncate -s 8M "$img"
mkfs.ext4 -q -F "$img"
dd if=/dev/urandom of="$blob" bs=1M count=2 status=none

printf '%s\n' '--- 写入前 ---'
dumpe2fs -h "$img" 2>/dev/null | grep -E 'Block count|Free blocks|Block size'
debugfs -w -R "write $blob /blob1" "$img"
printf '%s\n' '--- 第一次写入后 ---'
dumpe2fs -h "$img" 2>/dev/null | grep 'Free blocks'
printf '%s\n' '--- 第二次写入，预期耗尽 ---'
debugfs -w -R "write $blob /blob2" "$img" || true
dumpe2fs -h "$img" 2>/dev/null | grep 'Free blocks'
e2fsck -fn "$img"
