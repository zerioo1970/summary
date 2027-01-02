-- MySQL8.4新手教程/code/ch38/examples.sql
DROP DATABASE IF EXISTS ch38_test;
CREATE DATABASE ch38_test CHARACTER SET utf8mb4;
USE ch38_test;
CREATE TABLE product(id INT PRIMARY KEY, name VARCHAR(30), stock INT NOT NULL);
CREATE TABLE orders(id BIGINT AUTO_INCREMENT PRIMARY KEY, request_key VARCHAR(30) NOT NULL UNIQUE, created_at DATETIME NOT NULL);
CREATE TABLE order_item(order_id BIGINT NOT NULL, product_id INT NOT NULL, quantity INT NOT NULL, PRIMARY KEY(order_id,product_id));
INSERT INTO product VALUES(1,'监护仪',10),(2,'探头',5);

DELIMITER $$
CREATE PROCEDURE p_control(IN p_status VARCHAR(20), OUT p_result VARCHAR(100))
BEGIN
  DECLARE v_n INT DEFAULT 0;
  DECLARE v_text VARCHAR(30) DEFAULT '';
  IF p_status IS NULL THEN SET p_result='状态不能为空';
  ELSE
    CASE p_status WHEN 'paid' THEN SET p_result='待发货'; WHEN 'shipped' THEN SET p_result='运输中'; ELSE SET p_result='未知状态'; END CASE;
  END IF;
  WHILE v_n < 3 DO SET v_n=v_n+1; SET v_text=CONCAT(v_text,v_n); END WHILE;
  count_loop: LOOP SET v_n=v_n-1; IF v_n=0 THEN LEAVE count_loop; END IF; END LOOP;
  SET p_result=CONCAT(p_result,'/',v_text);
END$$

CREATE PROCEDURE p_sum_stock(OUT p_total INT)
BEGIN
  DECLARE v_done BOOLEAN DEFAULT FALSE;
  DECLARE v_stock INT;
  DECLARE c_stock CURSOR FOR SELECT stock FROM product ORDER BY id;
  DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_done=TRUE;
  SET p_total=0;
  OPEN c_stock;
  read_loop: LOOP
    FETCH c_stock INTO v_stock;
    IF v_done THEN LEAVE read_loop; END IF;
    SET p_total=p_total+v_stock;
  END LOOP;
  CLOSE c_stock;
END$$

CREATE PROCEDURE p_place_order(IN p_request_key VARCHAR(30), IN p_product_id INT, IN p_quantity INT, OUT p_order_id BIGINT)
BEGIN
  DECLARE v_stock INT DEFAULT NULL;
  DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_stock=NULL;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION
  BEGIN
    ROLLBACK;
    RESIGNAL;
  END;
  IF p_quantity <= 0 THEN SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644, MESSAGE_TEXT='数量必须大于 0'; END IF;
  START TRANSACTION;
  SELECT stock INTO v_stock FROM product WHERE id=p_product_id FOR UPDATE;
  IF v_stock IS NULL THEN SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644, MESSAGE_TEXT='商品不存在'; END IF;
  IF v_stock < p_quantity THEN SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644, MESSAGE_TEXT='库存不足'; END IF;
  UPDATE product SET stock=stock-p_quantity WHERE id=p_product_id;
  INSERT INTO orders(request_key,created_at) VALUES(p_request_key,NOW());
  SET p_order_id=LAST_INSERT_ID();
  INSERT INTO order_item VALUES(p_order_id,p_product_id,p_quantity);
  COMMIT;
END$$
DELIMITER ;
