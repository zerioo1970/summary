#!/bin/bash
# ~/scripts/hello.sh：第一个脚本，依次执行三条命令
echo "现在是：$(date '+%Y-%m-%d %H:%M:%S')"
echo "我是：$(whoami)，在主机 $(hostname) 上"
echo "当前目录：$PWD"
