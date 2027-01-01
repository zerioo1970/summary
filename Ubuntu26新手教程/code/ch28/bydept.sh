#!/bin/bash
# bydept.sh：按部门把员工姓名分别写进 dept-部门.txt
rm -f ~/ch28/dept-*.txt                 # 先清掉上次生成的，避免重复追加
while IFS=, read -r id name dept city pay; do
    [ "$id" = 工号 ] && continue
    echo "$name" >> ~/ch28/"dept-$dept.txt"
done < ~/ch28/staff.csv
for f in ~/ch28/dept-*.txt; do
    echo "== $(basename "$f")：$(wc -l < "$f") 人"
    cat "$f"
done
