#!/bin/bash
# staff.sh：逐行读员工表，按列处理
while IFS=, read -r id name dept city pay; do
    [ "$id" = 工号 ] && continue     # 跳过表头
    echo "$name 在 $city 的 $dept，工资 $pay"
done < ~/ch28/staff.csv
