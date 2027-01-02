-- MySQL8.4新手教程/code/ch24/examples.sql
USE shop;
WITH customer_total AS (
 SELECT customer_id, SUM(amount) AS total_amount FROM orders GROUP BY customer_id
)
SELECT c.name, t.total_amount FROM customer_total AS t
JOIN customer AS c ON c.id=t.customer_id
WHERE t.total_amount>=100000 ORDER BY t.total_amount DESC;

WITH RECURSIVE dept_tree AS (
 SELECT id,name,parent_id,0 AS level,CAST(name AS CHAR(200)) AS path FROM dept WHERE id=1
 UNION ALL
 SELECT d.id,d.name,d.parent_id,t.level+1,CONCAT(t.path,' > ',d.name)
 FROM dept AS d JOIN dept_tree AS t ON d.parent_id=t.id
)
SELECT id,name,level,path FROM dept_tree ORDER BY path;
