#!/bin/bash
# vmrun.sh [任务目录]：启动测试虚拟机（TCG 软件模拟），有任务目录时把它做成 LABEL=JOB 的磁盘让虚拟机执行，结果放 /vm/out/
cd /vm
J=()
if [ -n "$1" ]; then
  rm -f job.img; mkfs.ext4 -q -L JOB -d "$1" job.img 64M
  J=(-drive file=job.img,if=virtio,format=raw)
fi
EXTRA=${EXTRA:-}
: > serial.log
timeout ${VMT:-1500} qemu-system-x86_64 -machine q35 -accel tcg,thread=multi -smp 4 -m 2048 -cpu max \
  -device virtio-scsi-pci,id=scsi \
  -drive file=sda.qcow2,if=none,id=d0,format=qcow2 -device scsi-hd,drive=d0,bus=scsi.0 \
  -drive file=sdb.qcow2,if=none,id=d1,format=qcow2 -device scsi-hd,drive=d1,bus=scsi.0 \
  -drive file=sdc.qcow2,if=none,id=d2,format=qcow2 -device scsi-hd,drive=d2,bus=scsi.0 \
  -drive file=sdd.qcow2,if=none,id=d3,format=qcow2 -device scsi-hd,drive=d3,bus=scsi.0 \
  $EXTRA \
  -drive file=seed.img,if=virtio,format=raw "${J[@]}" \
  -netdev user,id=n0 -device virtio-net-pci,netdev=n0 \
  -display none -serial file:serial.log -no-reboot
echo "qemu exit $?"
if [ -n "$1" ]; then mkdir -p out; debugfs -R "cat /out.txt" job.img > out/$(basename "$1").txt 2>/dev/null; echo "result: out/$(basename $1).txt"; fi
