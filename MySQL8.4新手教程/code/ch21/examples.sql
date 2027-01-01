-- MySQL8.4新手教程/code/ch21/examples.sql
USE shop;
SELECT o.order_no, c.name AS customer_name, o.amount
FROM orders AS o
INNER JOIN customer AS c ON c.id = o.customer_id
ORDER BY o.id LIMIT 3;

SELECT o.order_no, c.name AS customer_name, e.name AS employee_name
FROM orders AS o
INNER JOIN customer AS c ON c.id = o.customer_id
INNER JOIN employee AS e ON e.id = o.employee_id
ORDER BY o.id LIMIT 3;
