P(){ echo "ubuntu@web01:~\$ $*"; eval "$@" 2>&1; }
cd /home/ubuntu
su - ubuntu -c 'nohup python3 webhook-test.py > recv.log 2>&1 &'
sleep 2
P 'cat /etc/health-check.conf'
P 'systemctl is-active fail2ban'
P 'echo SERVICES=\"nginx ssh fail2ban\" >> /etc/health-check.conf; cat /etc/health-check.conf'
P 'systemctl stop fail2ban; /usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
P 'systemctl start fail2ban; /usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
P 'cat recv.log'
echo "# --- 练习2 inode"
P 'df -i / /data'
P 'df --output=ipcent / | tail -1 | tr -d " %"'
cp /usr/local/bin/health-check.sh /root/hc.sh.orig
python3 - <<'PY'
p='/usr/local/bin/health-check.sh'; s=open(p).read()
s=s.replace('MEM_LIMIT=90                  # 内存使用率达到这个百分比就告警\n','MEM_LIMIT=90                  # 内存使用率达到这个百分比就告警\nINODE_LIMIT=85                # inode 使用率达到这个百分比就告警\n')
s=s.replace('''        problems="${problems}磁盘 $m 已用 ${use}%（上限 ${DISK_LIMIT}%）\\n"
    fi
''','''        problems="${problems}磁盘 $m 已用 ${use}%（上限 ${DISK_LIMIT}%）\\n"
    fi
    iuse=$(df --output=ipcent "$m" | tail -1 | tr -d ' %')
    if [ "$iuse" -ge "$INODE_LIMIT" ]; then
        problems="${problems}磁盘 $m 的 inode 已用 ${iuse}%（上限 ${INODE_LIMIT}%）\\n"
    fi
''')
open(p,'w').write(s)
PY
P 'diff /root/hc.sh.orig /usr/local/bin/health-check.sh'
P 'bash -n /usr/local/bin/health-check.sh && echo 语法没问题'
P 'echo INODE_LIMIT=1 >> /etc/health-check.conf; /usr/local/bin/health-check.sh; journalctl -t health-check -n 3 --no-pager'
P 'sed -i "/INODE_LIMIT/d" /etc/health-check.conf; /usr/local/bin/health-check.sh; journalctl -t health-check -n 2 --no-pager'
P 'tail -8 recv.log'
echo "# --- 去掉 continue 试试"
cp /usr/local/bin/health-check.sh /root/hc.sh.ex2
sed -i 's/^        continue .*$//' /usr/local/bin/health-check.sh
P 'umount /data; /usr/local/bin/health-check.sh; journalctl -t health-check -n 3 --no-pager; mount /data'
cp /root/hc.sh.ex2 /usr/local/bin/health-check.sh
/usr/local/bin/health-check.sh
echo "# --- 普通用户运行"
P 'su - ubuntu -c /usr/local/bin/health-check.sh'
P 'systemctl list-timers health-check.timer --no-pager | head -2'
# 恢复成本章正文版本，供后续章节使用
cp /root/hc.sh.orig /usr/local/bin/health-check.sh; sed -i '/SERVICES=/d' /etc/health-check.conf
