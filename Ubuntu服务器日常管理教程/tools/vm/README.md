# 测试虚拟机（第 7 部分起）

沙箱去掉了 CAP_SYS_ADMIN，不能 mount、不能用 LVM、没有 systemd，所以第 7 部分起在一台用 QEMU 软件模拟（TCG，没有 KVM）的 Ubuntu 26.04 虚拟机里实测。

- 镜像：`ubuntu-26.04-minimal-cloudimg-amd64.img`（cloud-images.ubuntu.com/minimal/releases/resolute/release/）做 backing file，系统盘 `sda.qcow2` 12G；空盘 `sdb` 10G、`sdc` 40G、`sdd` 5G，都挂在 virtio-scsi 上，所以设备名是 sda~sdd。
- `user-data`：cloud-init 建 ubuntu 用户、时区 Asia/Shanghai，关闭自动扩分区，装一个 `kiro-job.service`：开机时找到 LABEL=JOB 的磁盘就执行其中的 `job.sh`，输出写回 `out.txt` 后关机。
- `vmrun.sh 任务目录`：把任务目录用 `mkfs.ext4 -d` 做成 JOB 盘、启动虚拟机、等它关机，再用 `debugfs -R "cat /out.txt"` 取出结果（不需要 mount）。一次约 1~4 分钟。
- qemu、cloud-image-utils 装在 `.tools/w2604` 里，通过 `wru.sh` 运行。`jobs/j00` 装软件包，`j71`、`j72`… 对应各章。

## 第 8、9 部分和补测

- `jobs/j81*`（日志）、`j82*`（健康检查）、`j91*`（备份恢复）、`j92*`（故障处理）、`j93*`（综合实战）、`jC`（附录 C）对应各章；`jR12`、`jR41`、`jR42`、`jR43`、`jR55` 是回头补测第 1-2、4-1、4-2、4-3、5-5 章的任务。
- 每个任务控制在 3 分钟以内（开机约 60 秒）。
- `vmtty.sh 键入脚本`：串口接到标准输入，按"等待秒数 文本"逐行键入，用于第 9-2 章 fstab 写错后在紧急模式控制台里操作（`keys92.txt`）。做这类会弄坏系统的测试前先复制一份 `sda.qcow2`，测完换回来。
