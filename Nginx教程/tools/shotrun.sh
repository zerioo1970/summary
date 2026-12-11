#!/bin/bash
# 用宿主机网络启动根文件系统里的 nginx，截图后停止：bash shotrun.sh 网址 输出 宽 高 [网址 输出 宽 高 ...]
D=$(cd "$(dirname "$0")" && pwd)
python3 "$D/ns.py" --net -- /usr/sbin/nginx -g 'daemon off;' & P=$!
sleep 1.5; export HOME=/projects/sandbox/.tools/home
while [ $# -ge 4 ]; do node "$D/shot.mjs" "$1" "$2" "$3" "$4"; shift 4; done
kill $P; wait $P 2>/dev/null
