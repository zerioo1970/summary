-- MySQL8.4新手教程/code/ch24/exercises.sql
USE shop;
WITH active_total AS (
 SELECT customer_id,SUM(amount) AS total_amount FROM orders WHERE status<>4 GROUP BY customer_id
)
SELECT c.name,t.total_amount FROM active_total t JOIN customer c ON c.id=t.customer_id
WHERE t.total_amount>=100000 ORDER BY t.total_amount DESC;
WITH RECURSIVE tree AS (
 SELECT id,name,parent_id,0 AS level FROM dept WHERE id=2
 UNION ALL
 SELECT d.id,d.name,d.parent_id,t.level+1 FROM dept d JOIN tree t ON d.parent_id=t.id
)
SELECT id,name,level FROM tree ORDER BY level,id;
