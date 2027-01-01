-- 第 3 章：管理员首次创建练习库和练习账号
-- 执行身份：MySQL 管理员（例如 root）
-- 注意：脚本会删除并重建 shop_demo，只能用于本教程的练习库。

DROP DATABASE IF EXISTS shop_demo;
CREATE DATABASE shop_demo
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;

USE shop_demo;

CREATE TABLE category
(
    id   INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name VARCHAR(30)  NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_category_name (name)
) ENGINE = InnoDB;

CREATE TABLE product
(
    id          INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    code        VARCHAR(20)   NOT NULL,
    name        VARCHAR(100)  NOT NULL,
    category_id INT UNSIGNED  NOT NULL,
    price       DECIMAL(10,2) NOT NULL,
    stock       INT UNSIGNED  NOT NULL DEFAULT 0,
    listed_on   DATE          NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_product_code (code),
    KEY ix_product_category (category_id),
    CONSTRAINT fk_product_category
        FOREIGN KEY (category_id) REFERENCES category (id),
    CONSTRAINT ck_product_price CHECK (price >= 0)
) ENGINE = InnoDB;

INSERT INTO category (id, name)
VALUES (1, '主机'),
       (2, '探头'),
       (3, '耗材');

INSERT INTO product (code, name, category_id, price, stock, listed_on)
VALUES ('US-1001', '便携式彩超主机',       1, 168000.00,  5, '2026-01-10'),
       ('US-1002', '台式彩超主机',         1, 328000.00,  3, '2026-02-15'),
       ('US-1003', '入门型黑白超主机',     1,  68000.00,  8, '2025-11-20'),
       ('US-1004', '高端四维彩超主机',     1, 588000.00,  2, '2026-03-01'),
       ('US-1005', '床旁超声主机',         1, 218000.00,  4, '2026-04-08'),
       ('PR-2001', '腹部凸阵探头',         2,  18500.00, 12, '2026-01-12'),
       ('PR-2002', '浅表线阵探头',         2,  19800.00, 10, '2026-01-12'),
       ('PR-2003', '心脏相控阵探头',       2,  26500.00,  7, '2026-02-18'),
       ('PR-2004', '腔内探头',             2,  23800.00,  6, '2026-02-20'),
       ('PR-2005', '容积探头',             2,  42000.00,  4, '2026-03-05'),
       ('PR-2006', '经食道探头',           2,  68000.00,  2, '2026-03-18'),
       ('PR-2007', '小器官高频探头',       2,  31500.00,  5, '2026-04-02'),
       ('CS-3001', '超声耦合剂 250ml',     3,     18.00, 200, '2025-12-01'),
       ('CS-3002', '超声耦合剂 5L',        3,    128.00,  50, '2025-12-01'),
       ('CS-3003', '探头保护套 100只',     3,    260.00,  35, '2026-01-08'),
       ('CS-3004', '热敏打印纸 10卷',      3,    180.00,  80, '2026-01-15'),
       ('CS-3005', '穿刺架',               3,   2800.00, 15, '2026-02-12'),
       ('CS-3006', '探头消毒湿巾 50片',    3,    150.00, 60, '2026-02-25'),
       ('CS-3007', '一次性活检针 10支',    3,   1200.00, 25, '2026-03-12'),
       ('CS-3008', '超声设备防尘罩',       3,    320.00, 40, '2026-03-25');

-- 练习账号只能从 192.168.1.x 网段连接。
DROP USER IF EXISTS 'shop_user'@'192.168.1.%';
CREATE USER 'shop_user'@'192.168.1.%'
    IDENTIFIED WITH caching_sha2_password BY 'Shop#2026';

-- 只授权 shop_demo，不授权其他数据库。
GRANT SELECT, INSERT, UPDATE, DELETE,
      CREATE, ALTER, DROP, INDEX, REFERENCES,
      CREATE VIEW, SHOW VIEW,
      CREATE ROUTINE, ALTER ROUTINE, EXECUTE,
      TRIGGER, LOCK TABLES
ON shop_demo.*
TO 'shop_user'@'192.168.1.%';

-- 建完以后立即核对。
SELECT VERSION() AS mysql_version,
       DATABASE() AS current_database;

SELECT (SELECT COUNT(*) FROM category) AS category_count,
       (SELECT COUNT(*) FROM product)  AS product_count;

SHOW GRANTS FOR 'shop_user'@'192.168.1.%';
