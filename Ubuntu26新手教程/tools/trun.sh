#!/bin/bash
# trun.sh UID < 命令清单：以指定 UID（真实权限）逐行执行，像终端一样打印「提示符 + 命令 + 输出」。
T=/projects/sandbox/.tools; R=$T/u2604
cat > $R/tmp/.trun.in
python3 $T/trun.py $R/tmp/.trun.in > $R/tmp/.trun.sh
chmod 644 $R/tmp/.trun.sh
$T/asrun.sh "$1" "bash /tmp/.trun.sh" | sed -e "s@^/tmp/.trun.sh: line [0-9]*: @-bash: @" -e "s/^\([-dlcbrwxsStT]\{10\}\)\./\1/"
rm -f $R/tmp/.trun.sh $R/tmp/.trun.in
