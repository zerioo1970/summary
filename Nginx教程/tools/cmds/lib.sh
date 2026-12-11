# 测试脚本共用的函数：在根文件系统里以 www-data 后台运行 PriceApi，并能准确停止
start_api(){ cd /opt/priceapi; ASPNETCORE_URLS=${URLS:-http://127.0.0.1:5080} setpriv --reuid=www-data --regid=www-data --init-groups dotnet PriceApi.dll > /tmp/api${URLS##*:}.log 2>&1 & API_PID=$!; cd /root; for i in $(seq 40); do curl -s -o /dev/null ${URLS:-http://127.0.0.1:5080}/api/products && break; sleep 0.3; done; }
stop_api(){ kill $API_PID 2>/dev/null; wait $API_PID 2>/dev/null; }
