-- MySQL8.4新手教程/code/ch26/exercises.sql
USE ch26_test;
CREATE TABLE product_code (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  code VARCHAR(20) NOT NULL UNIQUE,
  name VARCHAR(50) NOT NULL,
  price DECIMAL(10,2) NOT NULL,
  CONSTRAINT chk_product_price CHECK (price >= 0)
);
INSERT INTO product_code(code, name, price) VALUES ('P001', '便携主机', 19800.00);
SELECT id, code, name, price FROM product_code;
