-- MySQL8.4新手教程/code/ch32/exercises.sql
USE ch32_test;
EXPLAIN SELECT id FROM customer_search
WHERE created_at >= '2026-01-02' AND created_at < '2026-01-03';
EXPLAIN SELECT id FROM customer_search
WHERE customer_code='000777' OR customer_code='000888';
