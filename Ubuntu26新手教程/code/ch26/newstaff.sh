#!/bin/bash
# newstaff.sh：问三个问题，把新员工追加到 staff.csv
read -p "工号：" id
read -p "姓名：" name
read -p "部门：" dept
echo "$id,$name,$dept" >> ~/ch26/staff.csv
echo "已添加：$id,$name,$dept"
tail -n 2 ~/ch26/staff.csv
