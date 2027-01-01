-- MySQL8.4新手教程/code/ch22/exercises.sql
USE shop;
SELECT p.id, p.name FROM product AS p
LEFT JOIN order_item AS i ON i.product_id=p.id
WHERE i.id IS NULL ORDER BY p.id;
SELECT e.name AS employee_name, m.name AS manager_name
FROM employee AS e LEFT JOIN employee AS m ON m.id=e.manager_id
WHERE e.dept_id=5 ORDER BY e.id;
