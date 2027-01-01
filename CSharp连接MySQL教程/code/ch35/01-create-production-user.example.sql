-- 由 MySQL 管理员按真实 IIS 服务器 IP 和密码修改后执行。
-- 不要把 REPLACE_WITH_SECRET 原样执行，也不要把真实密码提交到仓库。
CREATE USER 'invoice_web'@'192.168.1.23'
  IDENTIFIED BY 'REPLACE_WITH_SECRET';
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE
  ON invoice_demo.* TO 'invoice_web'@'192.168.1.23';
SHOW GRANTS FOR 'invoice_web'@'192.168.1.23';
