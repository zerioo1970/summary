-- MySQL8.4新手教程/code/ch37/examples.sql
DROP DATABASE IF EXISTS ch37_test;
CREATE DATABASE ch37_test CHARACTER SET utf8mb4;
USE ch37_test;

DELIMITER $$
CREATE PROCEDURE p_greet(IN p_name VARCHAR(30))
BEGIN
  SELECT CONCAT('你好，', p_name) AS message;
END$$

CREATE PROCEDURE p_price(
  IN p_unit_price DECIMAL(10,2),
  IN p_quantity INT,
  OUT p_total DECIMAL(12,2),
  INOUT p_discount DECIMAL(5,2)
)
BEGIN
  DECLARE v_original DECIMAL(12,2);
  SET v_original = p_unit_price * p_quantity;
  SET p_total = v_original * p_discount;
  SET p_discount = 1 - p_discount;
END$$
DELIMITER ;

CALL p_greet('张三');
SET @total = 0, @discount = 0.90;
CALL p_price(100.00, 3, @total, @discount);
SELECT @total AS total, @discount AS discount_saved;
SHOW CREATE PROCEDURE p_price;
