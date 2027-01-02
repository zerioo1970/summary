#!/bin/bash
# ttyrun.sh '命令'：在伪终端里以 root（run.sh）运行，输入取自环境变量 KEYS（printf %b 格式，每段之间停 1.5 秒，用 | 分隔），
# 用 pyte 渲染出最后的屏幕（80 列、300 行），去掉空行尾部。
T=/projects/sandbox/.tools
raw=$T/work/tty.raw
( sleep 2; IFS='|'; for k in $KEYS; do printf '%b' "$k"; sleep 1.5; done; sleep 3 ) | timeout ${TMO:-150} script -qfc "stty cols 80 rows 300; ${RUNNER:-$T/run.sh} 'export TERM=xterm-256color; $1'" $raw >/dev/null 2>&1
python3 - "$raw" <<'PY'
import sys;sys.path.insert(0,'/projects/sandbox/.tools/pylib');import pyte
s=pyte.Screen(80,300);st=pyte.ByteStream(s);st.feed(open(sys.argv[1],'rb').read())
lines=[l.rstrip() for l in s.display]
while lines and not lines[-1]: lines.pop()
out=[l for l in lines if not l.startswith('Script started') and not l.startswith('Script done')]
print('\n'.join(out))
PY
