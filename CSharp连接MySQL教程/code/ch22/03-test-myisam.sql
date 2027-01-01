-- code/ch22/03-test-myisam.sql
-- 只在本地 invoice_demo 练习库用有 CREATE 权限的管理员执行。
DROP TABLE IF EXISTS ch22_myisam_test;
CREATE TABLE ch22_myisam_test (
  id INT NOT NULL PRIMARY KEY,
  amount INT NOT NULL
) ENGINE=MyISAM;

INSERT INTO ch22_myisam_test VALUES (1, 10);
START TRANSACTION;
UPDATE ch22_myisam_test SET amount = 20 WHERE id = 1;
ROLLBACK;
SELECT ENGINE
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'invoice_demo' AND TABLE_NAME = 'ch22_myisam_test';
SELECT amount FROM ch22_myisam_test WHERE id = 1;
DROP TABLE ch22_myisam_test;
