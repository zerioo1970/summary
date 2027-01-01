#!/bin/bash
# avg.sh：算平均分（有错误，请找出来）
scores="80 90 70"
total=0
for s in $scores; do
    totle=$(( total + s ))
done
count=$(echo $scores | wc -w)
echo "总分：$total，平均分：$(( total / count ))"
