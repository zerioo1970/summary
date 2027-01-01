USE shop_demo;

CREATE OR REPLACE VIEW v_product_list AS
SELECT p.id,
       p.code,
       p.name,
       c.name AS category_name,
       p.price,
       p.stock,
       p.listed_on
FROM product AS p
JOIN category AS c ON c.id = p.category_id;

CREATE OR REPLACE VIEW v_category_summary AS
SELECT c.id AS category_id,
       c.name AS category_name,
       COUNT(p.id) AS product_count,
       COALESCE(SUM(p.stock), 0) AS total_stock
FROM category AS c
LEFT JOIN product AS p ON p.category_id = c.id
GROUP BY c.id, c.name;
