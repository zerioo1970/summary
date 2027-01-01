-- MySQL8.4新手教程/code/ch23/examples.sql
USE shop;
SELECT name, price FROM product
WHERE price > (SELECT AVG(price) FROM product)
ORDER BY price DESC, id;
SELECT c.id, c.name FROM customer AS c
WHERE EXISTS (SELECT 1 FROM orders AS o WHERE o.customer_id=c.id AND o.status=4)
ORDER BY c.id;
SELECT x.customer_id, x.total_amount FROM
 (SELECT customer_id, SUM(amount) AS total_amount FROM orders GROUP BY customer_id) AS x
WHERE x.total_amount >= 100000 ORDER BY x.total_amount DESC;
