-- MySQL8.4新手教程/code/ch21/exercises.sql
USE shop;
SELECT o.order_no, p.name AS product_name, i.quantity, i.price
FROM orders AS o
INNER JOIN order_item AS i ON i.order_id = o.id
INNER JOIN product AS p ON p.id = i.product_id
WHERE o.id = 1 ORDER BY i.id;

SELECT c.name AS customer_name, COUNT(*) AS order_count
FROM customer AS c INNER JOIN orders AS o ON o.customer_id = c.id
GROUP BY c.id, c.name ORDER BY order_count DESC, c.id LIMIT 3;
