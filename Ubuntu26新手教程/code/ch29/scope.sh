#!/bin/bash
# scope.sh：函数里的变量默认是全局的
name=外面
change() {
    name=函数里改了
    local tmp=局部变量
    echo "函数里：name=$name tmp=$tmp"
}
change
echo "函数外：name=$name tmp=$tmp"
