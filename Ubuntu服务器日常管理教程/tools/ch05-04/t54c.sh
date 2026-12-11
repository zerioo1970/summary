cd /projects/sandbox/.tools
pkill -f 'sleep 61[0-9]'; pkill -f 'tmux new -s wor[k]'
timeout 30 python3 bashdrive.py t54c.json s54c >/dev/null 2>&1; sleep 1
for f in c1 c2; do echo "=== $f"; sed -e 's/[[:space:]]*$//' s54c/$f.txt | grep -v '^$'; done
echo "=== survivors"; pgrep -af 'sleep 62[0-9]'
pkill -f 'sleep 62[0-9]'
echo "=== tmux test"
./wr.sh su - ubuntu -c 'export TMUX_TMPDIR=/home/ubuntu/logs/tmuxsock; mkdir -p $TMUX_TMPDIR; tmux -V; tmux new -d -s t1 "sleep 30"; tmux ls; tmux kill-server' 2>&1
