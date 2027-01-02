-- MySQL8.4新手教程/code/ch39/examples.sql
DROP DATABASE IF EXISTS ch39_test;
CREATE DATABASE ch39_test CHARACTER SET utf8mb4;
USE ch39_test;
CREATE TABLE product(id INT PRIMARY KEY, name VARCHAR(30) NOT NULL, price DECIMAL(10,2) NOT NULL);
CREATE TABLE price_log(
  id BIGINT AUTO_INCREMENT PRIMARY KEY,
  product_id INT NOT NULL,
  old_price DECIMAL(10,2) NOT NULL,
  new_price DECIMAL(10,2) NOT NULL,
  changed_at DATETIME NOT NULL,
  changed_by VARCHAR(288) NOT NULL
);
INSERT INTO product VALUES(1,'监护仪',1000.00);

DELIMITER $$
CREATE FUNCTION f_price_with_tax(p_price DECIMAL(10,2), p_rate DECIMAL(5,4))
RETURNS DECIMAL(10,2)
DETERMINISTIC
NO SQL
RETURN ROUND(p_price*(1+p_rate),2)$$

CREATE TRIGGER trg_product_bu
BEFORE UPDATE ON product FOR EACH ROW
BEGIN
  IF NEW.price < 0 THEN SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644, MESSAGE_TEXT='价格不能为负数'; END IF;
  SET NEW.price=ROUND(NEW.price,2);
END$$

CREATE TRIGGER trg_product_au
AFTER UPDATE ON product FOR EACH ROW
BEGIN
  IF NOT (OLD.price <=> NEW.price) THEN
    INSERT INTO price_log(product_id,old_price,new_price,changed_at,changed_by)
    VALUES(NEW.id,OLD.price,NEW.price,NOW(),CURRENT_USER());
  END IF;
END$$
DELIMITER ;

SELECT f_price_with_tax(100.00,0.1300) AS tax_price;
UPDATE product SET price=1099.876 WHERE id=1;
SELECT * FROM product;
SELECT product_id,old_price,new_price,changed_by FROM price_log;
