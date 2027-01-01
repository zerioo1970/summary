#!/bin/bash
# out.sh：函数用 echo 输出结果，调用方用 $( ) 接住
add() {
    echo $(( $1 + $2 ))
}
sum=$(add 3 5)
echo "3 + 5 = $sum"
ext() {
    echo "${1##*.}"
}
echo "扩展名：$(ext backup.tar.gz)"
