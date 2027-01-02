-- MySQL8.4新手教程/code/ch50/setup.sql
DROP PROCEDURE IF EXISTS shop.p_place_order_app;
DELIMITER $$
CREATE DEFINER='root'@'localhost' PROCEDURE shop.p_place_order_app(
  IN p_order_no VARCHAR(20),
  IN p_product_id INT UNSIGNED,
  IN p_quantity INT,
  OUT p_order_id BIGINT
)
SQL SECURITY DEFINER
BEGIN
  DECLARE v_stock INT;
  DECLARE v_price DECIMAL(10,2);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION
  BEGIN
    ROLLBACK;
    RESIGNAL;
  END;

  IF p_quantity <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644,
      MESSAGE_TEXT='数量必须大于 0';
  END IF;

  START TRANSACTION;
  SELECT stock,price INTO v_stock,v_price
  FROM shop.product WHERE id=p_product_id FOR UPDATE;
  IF v_stock < p_quantity THEN
    SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO=1644,
      MESSAGE_TEXT='库存不足';
  END IF;

  UPDATE shop.product SET stock=stock-p_quantity WHERE id=p_product_id;
  INSERT INTO shop.orders(
    order_no,customer_id,employee_id,order_time,status,amount,
    need_invoice,remark)
  VALUES(
    p_order_no,1,1,NOW(),0,v_price*p_quantity,0,'C# 存储过程演示');
  SET p_order_id=LAST_INSERT_ID();
  INSERT INTO shop.order_item(order_id,product_id,quantity,price)
  VALUES(p_order_id,p_product_id,p_quantity,v_price);
  COMMIT;
END$$
DELIMITER ;

CREATE USER IF NOT EXISTS 'order_app'@'127.0.0.1'
  IDENTIFIED BY 'Order#2026';
REVOKE ALL PRIVILEGES, GRANT OPTION FROM 'order_app'@'127.0.0.1';
GRANT SELECT ON shop.product TO 'order_app'@'127.0.0.1';
GRANT UPDATE (stock) ON shop.product TO 'order_app'@'127.0.0.1';
GRANT INSERT ON shop.orders TO 'order_app'@'127.0.0.1';
GRANT INSERT ON shop.order_item TO 'order_app'@'127.0.0.1';
GRANT EXECUTE ON PROCEDURE shop.p_place_order_app
  TO 'order_app'@'127.0.0.1';
