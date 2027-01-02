-- MySQL8.4新手教程/code/ch34/exercises.sql
-- 连接 A：先执行到 SLEEP；睡眠期间在连接 B 执行下方对应语句。
USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL REPEATABLE READ;
START TRANSACTION;
SELECT COUNT(*) AS first_count FROM product WHERE price >= 150;
SELECT SLEEP(5);
SELECT COUNT(*) AS second_count FROM product WHERE price >= 150;
COMMIT;
SELECT COUNT(*) AS after_commit FROM product WHERE price >= 150;

-- 连接 B（另开窗口执行）：
-- USE ch34_test;
-- INSERT INTO product VALUES (4, 190);
