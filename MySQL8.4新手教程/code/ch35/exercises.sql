-- MySQL8.4新手教程/code/ch35/exercises.sql
-- 连接 A
USE ch35_test;
START TRANSACTION;
SELECT quantity FROM stock WHERE id = 1 FOR UPDATE;
SELECT SLEEP(5);
COMMIT;

-- 连接 B（A 睡眠时在另一窗口执行）：
-- USE ch35_test;
-- SET SESSION innodb_lock_wait_timeout = 2;
-- UPDATE stock SET quantity = quantity + 1 WHERE id = 1;
-- SELECT quantity FROM stock WHERE id = 1;
