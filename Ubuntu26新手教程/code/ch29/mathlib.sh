#!/bin/bash
# mathlib.sh：练习 2 的两个函数
max() {
    if (( $1 > $2 )); then
        echo "$1"
    else
        echo "$2"
    fi
}
is_even() {
    (( $1 % 2 == 0 ))
}
echo "max 3 8 → $(max 3 8)"
echo "max 9 2 → $(max 9 2)"
for n in 4 7; do
    if is_even "$n"; then
        echo "$n 是偶数"
    else
        echo "$n 是奇数"
    fi
done
