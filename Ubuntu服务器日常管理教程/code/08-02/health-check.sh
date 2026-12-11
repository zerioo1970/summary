#!/bin/bash
# /usr/local/bin/health-check.sh
# 检查挂载点、磁盘、内存、服务、网站，有问题就发告警。由 health-check.timer 每 5 分钟执行一次。
# 不用 set -e：某一项检查的命令出错，也要接着做后面的检查，把问题都找出来。
set -u

# ---- 默认值。要改就写在 /etc/health-check.conf 里，那个文件会覆盖这里的值 ----
DISK_LIMIT=85                 # 磁盘使用率达到这个百分比就告警
MEM_LIMIT=90                  # 内存使用率达到这个百分比就告警
MOUNTS="/ /data"              # 要检查的挂载点，空格分开
SERVICES="nginx ssh"          # 要检查的服务，空格分开
URL="http://127.0.0.1/"       # 要检查的网站地址
WEBHOOK_URL=""                # 告警发到哪里（群机器人的 Webhook 地址）；空着就只写日志
STATE_FILE=/var/lib/health-check/last   # 记住上一次的问题，同样的问题不重复告警

if [ -f /etc/health-check.conf ]; then
    . /etc/health-check.conf
fi

problems=""                   # 发现的问题，每条后面加 \n（两个字符，发消息时变成换行）
host=$(hostname)

# ---- 发告警：把第 1 个参数作为消息内容，用企业微信群机器人的格式发出去 ----
send() {
    if [ -z "$WEBHOOK_URL" ]; then
        return
    fi
    resp=$(curl -sS --max-time 10 -H 'Content-Type: application/json' \
        -d "{\"msgtype\":\"text\",\"text\":{\"content\":\"$1\"}}" "$WEBHOOK_URL" 2>&1)
    # 群机器人成功时返回 {"errcode":0,"errmsg":"ok"}；出错时 HTTP 也可能是 200，所以看 errcode
    case "$resp" in
        *'"errcode":0'*) logger -t health-check "告警已发送" ;;
        *)               logger -t health-check -p user.err "告警发送失败：$resp" ;;
    esac
}

# ---- 1. 挂载点和磁盘空间 ----
for m in $MOUNTS; do
    if ! mountpoint -q "$m"; then
        problems="${problems}$m 没有挂载\n"
        continue                  # 没挂载就不用看使用率了，检查下一个
    fi
    use=$(df --output=pcent "$m" | tail -1 | tr -d ' %')
    if [ "$use" -ge "$DISK_LIMIT" ]; then
        problems="${problems}磁盘 $m 已用 ${use}%（上限 ${DISK_LIMIT}%）\n"
    fi
done

# ---- 2. 内存：(总量 - 可用) / 总量 ----
mem=$(free | awk '/^Mem:/ {printf "%d", ($2 - $7) * 100 / $2}')
if [ "$mem" -ge "$MEM_LIMIT" ]; then
    problems="${problems}内存已用 ${mem}%（上限 ${MEM_LIMIT}%）\n"
fi

# ---- 3. 服务 ----
for s in $SERVICES; do
    if ! systemctl is-active --quiet "$s"; then
        problems="${problems}服务 $s 没有运行（$(systemctl is-active "$s")）\n"
    fi
done

# ---- 4. 网站：只要状态码，连不上时 curl 输出 000 ----
code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 10 "$URL")
if [ "$code" != "200" ]; then
    problems="${problems}网站 $URL 返回 $code\n"
fi

# ---- 5. 记日志、发告警 ----
mkdir -p "$(dirname "$STATE_FILE")"
last=$(cat "$STATE_FILE" 2>/dev/null)

if [ -z "$problems" ]; then
    logger -t health-check "正常：磁盘、内存、服务、网站都没问题"
    if [ -n "$last" ]; then                       # 上次有问题，这次好了
        send "【恢复】$host 所有检查都正常了"
    fi
    : > "$STATE_FILE"                             # 清空记录
else
    printf '%b' "$problems" | logger -t health-check -p user.err   # 每个问题记一行
    if [ "$problems" != "$last" ]; then           # 和上次不一样才发，避免每 5 分钟发一遍
        send "【告警】$host\n$problems"
    fi
    printf '%s' "$problems" > "$STATE_FILE"
fi
