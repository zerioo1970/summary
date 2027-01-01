USE shop_demo;

SELECT id, code, name, price
FROM product
WHERE category_id = 2
ORDER BY price DESC;

SELECT category_id,
       COUNT(*) AS product_count,
       SUM(stock) AS total_stock
FROM product
GROUP BY category_id
ORDER BY category_id;
