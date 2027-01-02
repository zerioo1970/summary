-- MySQL8.4新手教程/code/ch22/examples.sql
USE shop;
SELECT c.id, c.name, o.order_no FROM customer AS c
LEFT JOIN orders AS o ON o.customer_id = c.id
WHERE c.id IN (2,11,12) ORDER BY c.id;
SELECT c.id, c.name FROM customer AS c
LEFT JOIN orders AS o ON o.customer_id = c.id
WHERE o.id IS NULL ORDER BY c.id;
SELECT e.name AS employee_name, m.name AS manager_name
FROM employee AS e LEFT JOIN employee AS m ON m.id = e.manager_id
ORDER BY e.id;
