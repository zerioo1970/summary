-- MySQL8.4新手教程/code/ch28/exercises.sql
USE ch28_test;
CREATE TABLE dept (
  id BIGINT UNSIGNED PRIMARY KEY,
  name VARCHAR(50) NOT NULL UNIQUE
);
CREATE TABLE employee (
  id BIGINT UNSIGNED PRIMARY KEY,
  dept_id BIGINT UNSIGNED NOT NULL,
  name VARCHAR(50) NOT NULL,
  CONSTRAINT fk_employee_dept FOREIGN KEY (dept_id) REFERENCES dept(id)
);
INSERT INTO dept VALUES (1, '销售部');
INSERT INTO employee VALUES (101, 1, '王芳'), (102, 1, '陈晨');
SELECT d.name AS dept_name, e.name AS employee_name FROM employee e JOIN dept d ON d.id=e.dept_id ORDER BY e.id;
