#!/bin/bash
# count.sh：倒数
n=${1:-3}
while (( n > 0 )); do
    echo "还剩 $n"
    (( n-- ))
done
echo "时间到"
