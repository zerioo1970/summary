-- MySQL8.4新手教程/code/ch27/exercises.sql
USE ch27_test;
CREATE TABLE customer_note (
  id BIGINT UNSIGNED PRIMARY KEY,
  customer_id BIGINT UNSIGNED NULL,
  content VARCHAR(100) NOT NULL,
  CONSTRAINT fk_note_customer FOREIGN KEY (customer_id)
    REFERENCES customer(id) ON DELETE SET NULL
);
INSERT INTO customer_note VALUES (1, 3, '待回访');
DELETE FROM customer WHERE id = 3;
SELECT id, customer_id, content FROM customer_note;
