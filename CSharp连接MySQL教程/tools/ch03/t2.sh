# cmd /c "mysql ... < 文件" 的等效：重定向执行脚本，成功时没有输出
cd /projects/sandbox/.tools/dmap/sql
echo 'C:\Users\zhang> mysql -h 192.168.1.60 -u root -p < D:\mysql-study\sql\01-create-invoice-demo.sql'
/projects/sandbox/.tools/mysql84/bin/mysql -h 127.0.0.1 -u root -pRoot#2026 < 01-create-invoice-demo.sql 2>&1 | grep -v "Using a password"; echo "退出码 $?"
