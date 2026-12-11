#!/bin/bash
# /usr/local/bin/golive-check.sh：上线前逐项检查，每项输出 ✅ 或 ❌，最后统计
# 用法：sudo golive-check.sh 网站域名        例如：sudo golive-check.sh company.local
set -u
SITE=${1:-company.local}
ok=0; bad=0

# check "说明" 命令…：命令成功（退出码 0）就算通过
check() {
    desc=$1; shift
    if "$@" >/dev/null 2>&1; then
        echo "✅ $desc"; ok=$((ok + 1))
    else
        echo "❌ $desc"; bad=$((bad + 1))
    fi
}

echo "== 系统 =="
check "主机名不是默认的 ubuntu"            test "$(hostname)" != "ubuntu"
check "时区是 Asia/Shanghai"               test "$(timedatectl show -p Timezone --value)" = "Asia/Shanghai"
check "时间已同步"                         test "$(timedatectl show -p NTPSynchronized --value)" = "yes"
check "没有待安装的安全更新"               sh -c '! apt list --upgradable 2>/dev/null | grep -q -- -security'
check "自动安全更新已开启"                 systemctl is-enabled --quiet unattended-upgrades

echo "== 登录和安全 =="
check "ssh 禁止密码登录"                   sh -c 'sshd -T | grep -qx "passwordauthentication no"'
check "ssh 禁止 root 登录"                 sh -c 'sshd -T | grep -qx "permitrootlogin no"'
check "防火墙已开启"                       sh -c 'ufw status | grep -q "Status: active"'
check "防火墙放行了 SSH"                   sh -c 'ufw status | grep -q "^OpenSSH"'
check "fail2ban 在保护 ssh"                fail2ban-client status sshd

echo "== 网站 =="
check "nginx 配置检查通过"                 nginx -t
check "nginx 在运行且开机自启"             sh -c 'systemctl is-active --quiet nginx && systemctl is-enabled --quiet nginx'
check "首页返回 200"                       sh -c "test \"\$(curl -s -o /dev/null -w '%{http_code}' -H 'Host: $SITE' http://127.0.0.1/)\" = 200"
check "首页是自己的网站，不是 nginx 默认页"  sh -c "curl -s -H 'Host: $SITE' http://127.0.0.1/ | grep -q '超声设备有限公司'"
check "不存在的页面返回 404"               sh -c "test \"\$(curl -s -o /dev/null -w '%{http_code}' -H 'Host: $SITE' http://127.0.0.1/no-such-page)\" = 404"

echo "== 磁盘、监控和备份 =="
check "所有分区使用率低于 80%"             sh -c '! df --output=pcent -x tmpfs -x devtmpfs -x squashfs | tail -n +2 | tr -d " %" | awk "\$1>=80" | grep -q .'
check "fstab 没有错误"                     findmnt --verify
check "健康检查定时器已启用"               systemctl is-enabled --quiet health-check.timer
check "备份定时器已启用"                   systemctl is-enabled --quiet server-backup.timer
check "最近一次备份没有失败"               sh -c '! systemctl is-failed --quiet server-backup.service'
check "24 小时内有过成功的备份"            sh -c 'find /var/backups/server -mindepth 1 -maxdepth 1 -mtime -1 | grep -q .'

echo "== 结果：通过 $ok 项，未通过 $bad 项 =="
[ "$bad" -eq 0 ]
