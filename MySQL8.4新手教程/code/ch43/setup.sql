-- MySQL8.4新手教程/code/ch43/setup.sql
DROP DATABASE IF EXISTS ch43_shop;
DROP DATABASE IF EXISTS ch43_log;
CREATE DATABASE ch43_shop CHARACTER SET utf8mb4;
CREATE DATABASE ch43_log CHARACTER SET utf8mb4;
CREATE TABLE ch43_shop.product(id INT PRIMARY KEY, name VARCHAR(30), price DECIMAL(10,2));
CREATE TABLE ch43_shop.price_audit(id BIGINT AUTO_INCREMENT PRIMARY KEY, product_id INT, old_price DECIMAL(10,2));
CREATE TABLE ch43_shop.backup_mark(id INT PRIMARY KEY, marked_at DATETIME);
CREATE TABLE ch43_log.backup_mark(id INT PRIMARY KEY, marked_at DATETIME);
INSERT INTO ch43_shop.product VALUES(1,'监护仪',1000.00),(2,'血氧仪',300.00);
INSERT INTO ch43_log.backup_mark VALUES(1,'2027-01-01 08:00:00');
DELIMITER $$
CREATE PROCEDURE ch43_shop.p_product_count(OUT p_count INT)
READS SQL DATA BEGIN SELECT COUNT(*) INTO p_count FROM ch43_shop.product; END$$
CREATE TRIGGER ch43_shop.trg_product_bu BEFORE UPDATE ON ch43_shop.product FOR EACH ROW
BEGIN INSERT INTO ch43_shop.price_audit(product_id,old_price) VALUES(OLD.id,OLD.price); END$$
CREATE EVENT ch43_shop.e_daily_mark ON SCHEDULE EVERY 1 DAY STARTS '2035-01-01 00:00:00'
DO INSERT INTO ch43_shop.backup_mark VALUES(YEAR(NOW())*10000+MONTH(NOW())*100+DAY(NOW()),NOW())$$
DELIMITER ;
