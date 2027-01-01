-- MySQL8.4新手教程/code/ch28/examples.sql
DROP DATABASE IF EXISTS ch28_test;
CREATE DATABASE ch28_test CHARACTER SET utf8mb4;
USE ch28_test;
CREATE TABLE author (id BIGINT UNSIGNED PRIMARY KEY, name VARCHAR(50) NOT NULL);
CREATE TABLE book (id BIGINT UNSIGNED PRIMARY KEY, title VARCHAR(100) NOT NULL);
CREATE TABLE book_author (
  book_id BIGINT UNSIGNED NOT NULL,
  author_id BIGINT UNSIGNED NOT NULL,
  role_name VARCHAR(20) NOT NULL DEFAULT '作者',
  PRIMARY KEY (book_id, author_id),
  CONSTRAINT fk_ba_book FOREIGN KEY (book_id) REFERENCES book(id),
  CONSTRAINT fk_ba_author FOREIGN KEY (author_id) REFERENCES author(id)
);
INSERT INTO author VALUES (1, '张三'), (2, '李四');
INSERT INTO book VALUES (10, '数据库入门');
INSERT INTO book_author VALUES (10, 1, '主编'), (10, 2, '作者');
SELECT b.title, a.name, ba.role_name FROM book_author ba JOIN book b ON b.id=ba.book_id JOIN author a ON a.id=ba.author_id ORDER BY a.id;
