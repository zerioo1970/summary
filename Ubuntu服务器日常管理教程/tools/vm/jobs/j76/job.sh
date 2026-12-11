P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
P 'swapon --show'
P 'free -h'
P 'df -h /'
P 'sudo fallocate -l 2G /swapfile'
P 'ls -lh /swapfile'
P 'sudo mkswap /swapfile'
P 'sudo chmod 600 /swapfile'
P 'ls -lh /swapfile'
P 'sudo swapon /swapfile'
P 'swapon --show'
P 'free -h'
P "echo '/swapfile  none  swap  sw  0  0' | sudo tee -a /etc/fstab"
P 'sudo findmnt --verify'
P 'sudo systemctl daemon-reload'
P 'cat /proc/sys/vm/swappiness'
P 'sysctl vm.swappiness'
echo "# --- 内存不够时"
P 'free -h'
python3 -c "
import time
a=[]
for i in range(26):
    a.append(bytearray(100*1024*1024)); time.sleep(0.2)
time.sleep(15)
" &
sleep 4
P 'vmstat 1 5'
P 'free -h'
P 'swapon --show'
P "ps -eo pid,rss,cmd --sort=-rss | head -2 | cut -c1-60"
wait
sleep 2
P 'free -h'
P 'vmstat 1 2'
echo "# --- swappiness"
P 'sudo sysctl vm.swappiness=10'
P "echo 'vm.swappiness = 10' | sudo tee /etc/sysctl.d/99-swappiness.conf"
P 'sudo sysctl --system | grep -B1 swappiness'
P 'sysctl vm.swappiness'
echo "# --- 权限不对"
P 'sudo fallocate -l 100M /swap2'
P 'sudo mkswap /swap2'
P 'sudo swapon /swap2'
P 'sudo swapoff /swap2; sudo rm /swap2'
P 'swapon --show'
