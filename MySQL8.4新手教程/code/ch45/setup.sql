-- MySQL8.4新手教程/code/ch45/setup.sql
DROP DATABASE IF EXISTS ch45_live;
CREATE DATABASE ch45_live CHARACTER SET utf8mb4;
CREATE TABLE ch45_live.product(id INT PRIMARY KEY, name VARCHAR(30), price DECIMAL(10,2));
INSERT INTO ch45_live.product VALUES(1,'监护仪',1000.00),(2,'血氧仪',300.00);
