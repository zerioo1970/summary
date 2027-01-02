-- 第 17 章练习答案：在 shop 数据库执行
SELECT CONCAT(code, ' - ', name, '（库存：', stock, '）') AS product_text
FROM product
WHERE id BETWEEN 1 AND 3
ORDER BY id;

SELECT id, code, stock,
       CASE
         WHEN stock = 0 THEN '缺货'
         WHEN stock < 10 THEN '偏低'
         ELSE '充足'
       END AS stock_level
FROM product
ORDER BY id;
