P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
J=/mnt/job
cd /home/ubuntu
cp $J/webhook-test.py /home/ubuntu/; chown ubuntu /home/ubuntu/webhook-test.py
P 'install -m 755 /mnt/job/health-check.sh /usr/local/bin/health-check.sh'
P 'ls -l /usr/local/bin/health-check.sh'
P 'bash -n /usr/local/bin/health-check.sh && echo 语法没问题'
P 'df -h / /data; free -m'
echo "# --- 第一次手动运行（没有告警地址）"
P '/usr/local/bin/health-check.sh; echo "退出码 $?"'
P 'journalctl -t health-check -n 3 --no-pager'
echo "# --- 假机器人"
su - ubuntu -c 'nohup python3 webhook-test.py > recv.log 2>&1 &'
sleep 2
P 'cat /home/ubuntu/recv.log'
P 'printf "WEBHOOK_URL=\"http://127.0.0.1:9000/send?key=test\"\n" > /etc/health-check.conf; chmod 600 /etc/health-check.conf; ls -l /etc/health-check.conf; cat /etc/health-check.conf'
P 'curl -sS -H "Content-Type: application/json" -d "{\"msgtype\":\"text\",\"text\":{\"content\":\"测试消息\"}}" "http://127.0.0.1:9000/send?key=test"; echo'
echo "# --- 停 nginx"
P 'systemctl stop nginx'
P '/usr/local/bin/health-check.sh'
P 'journalctl -t health-check -n 4 --no-pager'
P 'cat /home/ubuntu/recv.log'
P 'cat /var/lib/health-check/last; echo'
echo "# --- 再跑一次，不重复"
P '/usr/local/bin/health-check.sh'
P 'journalctl -t health-check -n 3 --no-pager'
echo "# --- 磁盘满"
P 'fallocate -l 13G /data/fill.img; df -h /data'
P '/usr/local/bin/health-check.sh'
P 'tail -6 /home/ubuntu/recv.log'
P 'rm /data/fill.img; systemctl start nginx'
P '/usr/local/bin/health-check.sh'
P 'tail -4 /home/ubuntu/recv.log'
P 'journalctl -t health-check -n 3 --no-pager'
echo "# --- 没挂载"
P 'umount /data && /usr/local/bin/health-check.sh; tail -4 /home/ubuntu/recv.log; mount /data; /usr/local/bin/health-check.sh'
echo "# --- 内存阈值"
P 'echo MEM_LIMIT=5 >> /etc/health-check.conf; /usr/local/bin/health-check.sh; tail -4 /home/ubuntu/recv.log; sed -i "/MEM_LIMIT/d" /etc/health-check.conf; /usr/local/bin/health-check.sh'
echo "# --- printf 改坏"
P 'problems="磁盘 / 已用 90%（上限 85%）\n"; printf "$problems"'
P 'printf "%b" "$problems"'
echo "# --- 告警地址写错"
P 'cp /etc/health-check.conf /root/hc.bak; echo WEBHOOK_URL=\"http://127.0.0.1:9001/send\" >> /etc/health-check.conf; systemctl stop nginx; /usr/local/bin/health-check.sh; journalctl -t health-check -n 3 --no-pager'
P 'echo WEBHOOK_URL=\"https://qyapi.weixin.qq.com/cgi-bin/webhook/send?key=00000000-0000-0000-0000-000000000000\" >> /etc/health-check.conf; rm -f /var/lib/health-check/last; /usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
cp /root/hc.bak /etc/health-check.conf; systemctl start nginx; /usr/local/bin/health-check.sh
echo "# --- 定时器"
P 'cp /mnt/job/health-check.service /mnt/job/health-check.timer /etc/systemd/system/; cat /etc/systemd/system/health-check.service /etc/systemd/system/health-check.timer'
P 'systemd-analyze verify /etc/systemd/system/health-check.service /etc/systemd/system/health-check.timer'
P 'systemd-analyze calendar "*:0/5" | head -3'
P 'systemctl daemon-reload; systemctl enable --now health-check.timer'
P 'systemctl list-timers health-check.timer --no-pager'
P 'systemctl start health-check.service; systemctl status health-check.service --no-pager | head -12'
date
for i in $(seq 1 40); do sleep 5; n=$(journalctl -u health-check.service --since "-4min" --no-pager | grep -c "Finished"); [ "$n" -ge 2 ] && break; done
date
P 'journalctl -u health-check.service -n 6 --no-pager'
P 'journalctl -t health-check -n 3 --no-pager'
P 'systemctl list-timers health-check.timer --no-pager'
