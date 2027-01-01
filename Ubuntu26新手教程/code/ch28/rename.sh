#!/bin/bash
# rename.sh：把当前目录所有 .jpeg 文件改成 .jpg
for f in *.jpeg; do
    [ -e "$f" ] || continue              # 一个 .jpeg 都没有时跳过
    new="${f%.jpeg}.jpg"
    mv -v -- "$f" "$new"
done
