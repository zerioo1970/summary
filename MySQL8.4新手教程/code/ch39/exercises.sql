-- MySQL8.4新手教程/code/ch39/exercises.sql
USE ch39_test;
-- 名称变化但价格不变，不应新增价格日志
UPDATE product SET name='监护仪 Pro' WHERE id=1;
SELECT COUNT(*) AS log_count_after_name FROM price_log;

-- BEFORE 触发器主动拒绝，产品和日志都不变
UPDATE product SET price=-1 WHERE id=1;
SELECT price FROM product WHERE id=1;
SELECT COUNT(*) AS log_count_after_error FROM price_log;

SHOW CREATE FUNCTION f_price_with_tax;
SHOW TRIGGERS FROM ch39_test;
