-- MySQL8.4新手教程/code/ch29/exercises.sql
USE ch29_test;
CREATE INDEX idx_member_city ON member(city);
SHOW INDEX FROM member WHERE Key_name='idx_member_city';
SELECT id,name,city FROM member WHERE city='北京';
