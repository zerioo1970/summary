#!/bin/bash
# run.sh 清单名 [net] ：在新测试环境里执行并清理输出
cd /projects/sandbox/.tools
NET=${2:+1} timeout ${T:-150} script -qc "./wru.sh bash /opt/t/rs.sh /opt/t/$1 $2" /dev/null | tr -d '\r' | sed -E 's/\x1b\[[0-9;:]*m//g; s/\x1b\]8;;[^\x1b]*\x1b\\//g; s/^([dlcrwxtsS-]{10})\+/\1/'
