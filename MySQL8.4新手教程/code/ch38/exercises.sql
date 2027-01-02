-- MySQL8.4新手教程/code/ch38/exercises.sql
USE ch38_test;
SET @result=NULL;
CALL p_control('paid',@result);
SELECT @result AS control_result;
SET @total=NULL;
CALL p_sum_stock(@total);
SELECT @total AS total_stock;

SET @order_id=NULL;
CALL p_place_order('REQ-001',1,3,@order_id);
SELECT @order_id AS order_id, stock FROM product WHERE id=1;
SELECT * FROM orders;
SELECT * FROM order_item;

-- 库存不足：主动 SIGNAL 1644，三张表不变
CALL p_place_order('REQ-002',1,99,@order_id);
SELECT stock,(SELECT COUNT(*) FROM orders) AS order_count FROM product WHERE id=1;

-- 重复请求键：库存先减，INSERT 报 1062，HANDLER 回滚库存
CALL p_place_order('REQ-001',1,2,@order_id);
SELECT stock,(SELECT COUNT(*) FROM orders) AS order_count FROM product WHERE id=1;
