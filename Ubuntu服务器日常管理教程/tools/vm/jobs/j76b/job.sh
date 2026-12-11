P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
echo "# --- 重启后"
P 'swapon --show'
P 'sysctl vm.swappiness'
echo "# --- 真正用上 swap（占 2.2G，内存只有 1.9G）"
sysctl -q vm.swappiness=60
cat > /root/eat.py <<'PY'
import time,sys
n=int(sys.argv[1]); a=[]
for i in range(n):
    a.append(b'x'*(100*1024*1024)); time.sleep(0.3)
time.sleep(20)
PY
python3 /root/eat.py 22 &
sleep 9
P 'vmstat 2 4'
P 'free -h'
P 'swapon --show'
P "top -b -n 1 | head -5"
wait
echo "# --- 没有 swap 时内存耗尽"
P 'sudo swapoff -a'
P 'free -h'
python3 /root/eat.py 25 &
PID=$!
wait $PID; echo "python 退出码 $?"
P "sudo dmesg | grep -i -E 'out of memory|oom-kill|Killed process' | tail -3"
P "sudo journalctl -k --no-pager | grep -i -E 'Out of memory' | tail -2"
P "sudo journalctl -k --no-pager | grep -c oom"
P 'sudo swapon -a'
P 'swapon --show'
