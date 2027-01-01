USE shop_demo;

DROP PROCEDURE IF EXISTS get_products;
DROP PROCEDURE IF EXISTS get_category_stock;
DROP PROCEDURE IF EXISTS add_to_number;
DROP PROCEDURE IF EXISTS get_product_dashboard;
DROP PROCEDURE IF EXISTS adjust_stock;
DROP FUNCTION IF EXISTS fn_price_level;

DELIMITER $$

CREATE PROCEDURE get_products(
    IN p_category_id INT,
    IN p_min_price DECIMAL(10,2),
    IN p_max_price DECIMAL(10,2)
)
BEGIN
    SELECT id, code, name, category_id, price, stock
    FROM product
    WHERE (p_category_id IS NULL OR category_id = p_category_id)
      AND (p_min_price IS NULL OR price >= p_min_price)
      AND (p_max_price IS NULL OR price <= p_max_price)
    ORDER BY price;
END$$

CREATE PROCEDURE get_category_stock(
    IN p_category_id INT,
    OUT p_total INT
)
BEGIN
    SELECT COALESCE(SUM(stock), 0)
    INTO p_total
    FROM product
    WHERE category_id = p_category_id;
END$$

CREATE PROCEDURE add_to_number(
    INOUT p_number INT,
    IN p_amount INT
)
BEGIN
    SET p_number = p_number + p_amount;
END$$

CREATE PROCEDURE get_product_dashboard()
BEGIN
    SELECT COUNT(*) AS product_count,
           SUM(stock) AS total_stock
    FROM product;

    SELECT c.name AS category_name,
           COUNT(p.id) AS product_count
    FROM category AS c
    LEFT JOIN product AS p ON p.category_id = c.id
    GROUP BY c.id, c.name
    ORDER BY c.id;
END$$

CREATE PROCEDURE adjust_stock(
    IN p_product_id INT,
    IN p_change INT
)
BEGIN
    UPDATE product
    SET stock = CAST(stock AS SIGNED) + p_change
    WHERE id = p_product_id
      AND CAST(stock AS SIGNED) + p_change >= 0;

    IF ROW_COUNT() = 0 THEN
        IF NOT EXISTS (SELECT 1 FROM product WHERE id = p_product_id) THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Product not found';
        ELSE
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Insufficient stock';
        END IF;
    END IF;

    SELECT id, code, stock
    FROM product
    WHERE id = p_product_id;
END$$

CREATE FUNCTION fn_price_level(p_price DECIMAL(10,2))
RETURNS VARCHAR(10)
DETERMINISTIC
NO SQL
BEGIN
    RETURN CASE
        WHEN p_price >= 100000 THEN '高价'
        WHEN p_price >= 10000  THEN '中价'
        ELSE '低价'
    END;
END$$

DELIMITER ;

CALL get_products(2, 20000, NULL);
CALL get_category_stock(2, @total);
SELECT @total AS category_stock;
SET @number = 10;
CALL add_to_number(@number, 5);
SELECT @number AS number_after_call;
CALL adjust_stock(1, -1);
CALL adjust_stock(1, 1);
CALL get_product_dashboard();
SELECT code, name, fn_price_level(price) AS price_level
FROM product
ORDER BY id;
