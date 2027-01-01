USE shop_demo;
DROP PROCEDURE IF EXISTS get_product_count;
DELIMITER $$
CREATE PROCEDURE get_product_count()
BEGIN
    SELECT COUNT(*) AS product_count
    FROM product;
END$$
DELIMITER ;
CALL get_product_count();
SHOW CREATE PROCEDURE get_product_count;
