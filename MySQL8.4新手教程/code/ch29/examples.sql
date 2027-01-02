-- MySQL8.4新手教程/code/ch29/examples.sql
DROP DATABASE IF EXISTS ch29_test;
CREATE DATABASE ch29_test CHARACTER SET utf8mb4;
USE ch29_test;
CREATE TABLE member (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  mobile VARCHAR(20) NOT NULL,
  name VARCHAR(50) NOT NULL,
  city VARCHAR(30) NOT NULL,
  INDEX idx_member_mobile (mobile)
);
INSERT INTO member(mobile,name,city) VALUES
('13800000003','王五','上海'),('13800000001','张三','北京'),('13800000002','李四','广州');
SELECT id,mobile,name,city FROM member WHERE id=2;
SELECT id,mobile,name,city FROM member WHERE mobile='13800000001';
SHOW INDEX FROM member;
