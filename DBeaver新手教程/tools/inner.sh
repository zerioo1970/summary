#!/bin/bash
D=$(cd "$(dirname "$0")" && pwd)
. "$D/env.sh"
mkdir -p $T/xkbbin && cp -u $X/usr/bin/xkbcomp $T/xkbbin/
mount -t overlay -o lowerdir=$T/xkbbin:/usr/bin none /usr/bin
ip link set lo up
ip addr add 192.168.1.60/24 dev lo
ip addr add 192.168.1.20/24 dev lo
[ -z "$RAW" ] && ip route replace local 192.168.1.60 dev lo src 192.168.1.20 table local
mkdir -p $T/run $T/shots
if [ -z "$NODB" ]; then
  mysqld --no-defaults --user=root --basedir=$T/mysql84 --datadir=$T/data84 \
    --socket=$T/run/mysql.sock --pid-file=$T/run/mysqld.pid --port=3306 \
    --log-error=$T/run/mysqld.err --mysqlx=OFF ${MYSQLD_OPTS} &
  for i in $(seq 60); do mysqladmin --socket=$T/run/mysql.sock -uroot -p"$ROOTPW" ping >/dev/null 2>&1 && break; mysqladmin --socket=$T/run/mysql.sock -uroot ping >/dev/null 2>&1 && break; sleep 0.5; done
fi
ACT=$1; shift
for s in "$@"; do echo "== SQL $s"; mysql --socket=$T/run/mysql.sock -uroot ${ROOTPW:+-p$ROOTPW} --table < "$s" 2>&1; done
if [ -z "$GUI" ] || [ "$GUI" = 1 ]; then
  Xvfb :9 -screen 0 ${SCREEN:-1280x800x24} -nolisten tcp >$T/run/xvfb.out 2>&1 &
  export DISPLAY=:9; sleep 1
  metacity --replace >$T/run/metacity.out 2>&1 &
  sleep 1
  DBEAVER_ARGS=()
  [ -n "${DBCON:-}" ] && DBEAVER_ARGS=(-con "$DBCON")
  (cd $T/dbeaver && ./dbeaver -nl ${DBLANG:-zh} "${DBEAVER_ARGS[@]}" >$T/run/dbeaver.out 2>&1) &
fi
if [ -n "$ACT" ] && [ "$ACT" != - ]; then
  case "$ACT" in
    *.sh) bash "$ACT" ;;
    *) python3 "$D/drive.py" "$ACT" ;;
  esac
fi
[ -z "$NODB" ] && mysqladmin --socket=$T/run/mysql.sock -uroot ${ROOTPW:+-p$ROOTPW} shutdown 2>/dev/null
kill $(jobs -p) 2>/dev/null; sleep 1
