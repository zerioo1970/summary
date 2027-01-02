#!/bin/bash
# total.sh：比较两种写法数出来的人数
count=0
tail -n +2 ~/ch28/staff.csv | while IFS=, read -r id rest; do
    (( count++ ))
done
echo "管道写法：$count 人"

count=0
while IFS=, read -r id rest; do
    [ "$id" = 工号 ] && continue
    (( count++ ))
done < ~/ch28/staff.csv
echo "重定向写法：$count 人"
