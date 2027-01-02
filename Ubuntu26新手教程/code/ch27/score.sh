#!/bin/bash
# score.sh：按分数给等级
n=${1:?用法：./score.sh 分数}
if (( n >= 90 )); then
    echo "优秀"
elif (( n >= 60 )); then
    echo "及格"
else
    echo "不及格"
fi
