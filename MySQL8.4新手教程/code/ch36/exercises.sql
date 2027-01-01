-- MySQL8.4新手教程/code/ch36/exercises.sql
USE ch36_test;
DROP VIEW IF EXISTS v_sales_employee;
CREATE VIEW v_sales_employee AS
SELECT id, name, dept
FROM employee
WHERE dept = '销售部'
WITH CHECK OPTION;
SELECT * FROM v_sales_employee ORDER BY id;

-- 应报 1369：更新后不再满足视图条件
UPDATE v_sales_employee SET dept = '财务部' WHERE id = 2;

-- 应报 1288：聚合视图不可更新
UPDATE v_dept_summary SET people = 99 WHERE dept = '销售部';
