USE shop_demo;

DROP PROCEDURE IF EXISTS get_product_count;

CREATE PROCEDURE get_product_count()
BEGIN
    SELECT COUNT(*) AS product_count
    FROM product;
END
