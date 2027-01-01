#!/bin/bash
# sum.sh：算 1 到 N 的和，以及其中偶数的和
n=${1:-100}
total=0
even=0
for (( i=1; i<=n; i++ )); do
    (( total += i ))
    if (( i % 2 == 0 )); then
        (( even += i ))
    fi
done
echo "1 到 $n 的和：$total"
echo "其中偶数的和：$even"
