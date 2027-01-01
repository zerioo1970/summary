-- MySQL8.4新手教程/code/ch36/examples.sql
DROP DATABASE IF EXISTS ch36_test;
CREATE DATABASE ch36_test CHARACTER SET utf8mb4;
USE ch36_test;
CREATE TABLE employee (
  id INT PRIMARY KEY,
  name VARCHAR(30) NOT NULL,
  dept VARCHAR(30) NOT NULL,
  salary DECIMAL(10,2) NOT NULL,
  active BOOLEAN NOT NULL DEFAULT TRUE
) ENGINE=InnoDB;
INSERT INTO employee VALUES
 (1,'张三','销售部',12000,TRUE),(2,'李四','销售部',11000,TRUE),(3,'王五','财务部',13000,FALSE);

CREATE VIEW v_active_employee AS
SELECT id, name, dept FROM employee WHERE active = TRUE
WITH CASCADED CHECK OPTION;
SELECT * FROM v_active_employee ORDER BY id;

UPDATE v_active_employee SET dept='大客户部' WHERE id=1;
SELECT id, dept FROM employee WHERE id=1;

CREATE VIEW v_dept_summary AS
SELECT dept, COUNT(*) AS people, SUM(salary) AS total_salary
FROM employee GROUP BY dept;
SELECT * FROM v_dept_summary ORDER BY dept;

SHOW CREATE VIEW v_active_employee;
