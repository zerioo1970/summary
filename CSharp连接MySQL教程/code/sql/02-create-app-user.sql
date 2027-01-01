-- code/sql/02-create-app-user.sql
-- 建程序专用账号 app_invoice：只能操作 invoice_demo 库，不能建表、删表，也碰不到别的库。
-- '%' 表示从任何电脑都可以用这个账号登录；第 2 章讲怎样改成只允许某个网段。
DROP USER IF EXISTS 'app_invoice'@'%';
CREATE USER 'app_invoice'@'%' IDENTIFIED BY 'Inv#App2027';
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE ON invoice_demo.* TO 'app_invoice'@'%';
