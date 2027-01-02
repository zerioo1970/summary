-- MySQL8.4新手教程/code/ch23/exercises.sql
USE shop;
SELECT name, price FROM product
WHERE price=(SELECT MAX(price) FROM product);
SELECT name, 'customer' AS source FROM customer WHERE city='上海'
UNION ALL
SELECT name, 'employee' FROM employee WHERE dept_id=3
ORDER BY source, name;
