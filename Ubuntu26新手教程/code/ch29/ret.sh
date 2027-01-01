#!/bin/bash
# ret.sh：return 设置函数的退出码
is_big() {
    if (( $1 > 100 )); then
        return 0
    else
        return 1
    fi
}
is_big 150; echo "is_big 150 → $?"
is_big 50;  echo "is_big 50 → $?"
if is_big 200; then echo "200 很大"; fi
big() { return 300; }
big; echo "return 300 → $?"
