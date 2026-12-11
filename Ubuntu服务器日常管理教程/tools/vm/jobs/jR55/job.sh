P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
systemctl enable --now shopapp >/dev/null 2>&1; sleep 2
mkdir -p /etc/systemd/system/shopapp.service.d
printf '[Service]\nMemoryMax=200M\nCPUQuota=50%%\nLimitNOFILE=4096\n' > /etc/systemd/system/shopapp.service.d/limits.conf
P 'systemctl daemon-reload; systemctl restart shopapp'
sleep 2
P 'systemctl show shopapp -p MemoryMax -p CPUQuotaPerSecUSec -p LimitNOFILE'
P 'prlimit -n -p $(pgrep -u shopapp python3)'
P 'systemctl status shopapp --no-pager | head -9'
P 'ls -l /proc/$(pgrep -u shopapp python3)/fd'
echo "# === daemon-reload 不 restart"
P 'sed -i "s/MemoryMax=200M/MemoryMax=150M/; s/LimitNOFILE=4096/LimitNOFILE=2048/" /etc/systemd/system/shopapp.service.d/limits.conf; systemctl daemon-reload'
P 'systemctl show shopapp -p MemoryMax -p LimitNOFILE; prlimit -n -p $(pgrep -u shopapp python3) | tail -1'
P 'cat /sys/fs/cgroup/system.slice/shopapp.service/memory.max'
P 'systemctl restart shopapp; sleep 2; prlimit -n -p $(pgrep -u shopapp python3) | tail -1'
rm -rf /etc/systemd/system/shopapp.service.d; systemctl daemon-reload; systemctl disable --now shopapp >/dev/null 2>&1
echo "# === OOM"
P 'systemd-run --unit=memtest -p MemoryMax=100M -p MemorySwapMax=0 /usr/bin/python3 -c "a=bytearray(300*1024*1024)"'
sleep 6
P 'systemctl status memtest --no-pager | head -8'
P 'journalctl -u memtest --no-pager | tail -4'
P 'journalctl -k --no-pager | grep -i -E "out of memory|oom-kill" | tail -3'
systemctl reset-failed memtest 2>/dev/null
echo "# === nginx 练习2"
P 'P=$(cat /run/nginx.pid); ps -o pid,ni,cmd -p $P; prlimit -n -p $P; ls /proc/$P/fd | wc -l; cat /proc/$P/oom_score_adj'
