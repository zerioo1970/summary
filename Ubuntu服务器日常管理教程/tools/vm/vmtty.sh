#!/bin/bash
# vmtty.sh 键入脚本：启动虚拟机，串口接 stdin/stdout，键入脚本每行 "秒数 文本" 表示等待后输入文本+回车
cd /vm
: > serial.log
( while read -r s t; do sleep "$s"; printf '%s\r' "$t"; done < "$1"; sleep 600 ) | \
timeout ${VMT:-170} qemu-system-x86_64 -machine q35 -accel tcg,thread=multi -smp 4 -m 2048 -cpu max \
  -device virtio-scsi-pci,id=scsi \
  -drive file=sda.qcow2,if=none,id=d0,format=qcow2 -device scsi-hd,drive=d0,bus=scsi.0 \
  -drive file=sdb.qcow2,if=none,id=d1,format=qcow2 -device scsi-hd,drive=d1,bus=scsi.0 \
  -drive file=sdc.qcow2,if=none,id=d2,format=qcow2 -device scsi-hd,drive=d2,bus=scsi.0 \
  -drive file=sdd.qcow2,if=none,id=d3,format=qcow2 -device scsi-hd,drive=d3,bus=scsi.0 \
  -drive file=seed.img,if=virtio,format=raw \
  -netdev user,id=n0 -device virtio-net-pci,netdev=n0 \
  -display none -serial stdio -monitor none -no-reboot > serial.log 2>&1
echo "qemu exit $?"
