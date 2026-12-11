#!/bin/bash
# 宿主机网络里启动根文件系统的 nginx 和 PriceApi，执行一段准备命令后，运行浏览器脚本：bash brun.sh "准备命令" 网址 [截图 宽 高]
D=$(cd "$(dirname "$0")" && pwd)
PREP="$1"; shift
python3 "$D/ns.py" --net -- /usr/bin/bash -c "source /opt/lib.sh; $PREP; nginx; start_api; touch /tmp/ready; sleep 25" & P=$!
for i in $(seq 40); do [ -f /projects/sandbox/.tools/u2604/opt/ready ] && break; sleep 0.5; curl -s -o /dev/null http://127.0.0.1/ 2>/dev/null && curl -s -o /dev/null http://127.0.0.1:5080/api/products && break; done
sleep 1; HOME=/projects/sandbox/.tools/home node "$D/browse.mjs" "$@"
kill $P 2>/dev/null; wait $P 2>/dev/null
