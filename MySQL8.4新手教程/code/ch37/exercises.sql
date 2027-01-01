-- MySQL8.4新手教程/code/ch37/exercises.sql
USE ch37_test;
DROP PROCEDURE IF EXISTS p_stock_value;
DELIMITER $$
CREATE PROCEDURE p_stock_value(
  IN p_price DECIMAL(10,2),
  IN p_quantity INT,
  OUT p_value DECIMAL(12,2)
)
BEGIN
  DECLARE v_checked_quantity INT DEFAULT 0;
  SET v_checked_quantity = GREATEST(p_quantity, 0);
  SET p_value = p_price * v_checked_quantity;
END$$
DELIMITER ;

SET @stock_value = NULL;
CALL p_stock_value(25.50, 4, @stock_value);
SELECT @stock_value AS stock_value;

DROP PROCEDURE p_stock_value;
SHOW PROCEDURE STATUS WHERE Db = 'ch37_test';
