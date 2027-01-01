-- MySQL8.4新手教程/code/ch48/setup.sql
CREATE USER IF NOT EXISTS 'shop_reader'@'127.0.0.1'
  IDENTIFIED BY 'Reader#2026';
GRANT SELECT ON shop.* TO 'shop_reader'@'127.0.0.1';
