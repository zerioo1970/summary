-- MySQL 8.4 新手教程 示例库 shop
-- 用途：重建示例库。练习改坏了数据，随时重新运行一遍即可恢复初始状态。
-- 运行方法（第 10 章）：在 mysql> 里执行 source D:/mysql-study/00-reset-shop.sql
-- 注意：会先删除已有的 shop 库！

DROP DATABASE IF EXISTS shop;
CREATE DATABASE shop;
USE shop;

-- 部门：parent_id 是上级部门的 id，总经理办公室没有上级
CREATE TABLE dept (
  id        INT UNSIGNED NOT NULL AUTO_INCREMENT COMMENT '部门编号',
  name      VARCHAR(30)  NOT NULL                COMMENT '部门名称',
  parent_id INT UNSIGNED NULL                    COMMENT '上级部门编号',
  PRIMARY KEY (id)
) COMMENT = '部门';

-- 员工：manager_id 是直接上级的员工 id
CREATE TABLE employee (
  id         INT UNSIGNED  NOT NULL AUTO_INCREMENT COMMENT '员工编号',
  name       VARCHAR(20)   NOT NULL                COMMENT '姓名',
  dept_id    INT UNSIGNED  NOT NULL                COMMENT '所属部门编号',
  manager_id INT UNSIGNED  NULL                    COMMENT '直接上级的员工编号',
  phone      VARCHAR(20)   NULL                    COMMENT '手机号',
  hire_date  DATE          NOT NULL                COMMENT '入职日期',
  salary     DECIMAL(10,2) NOT NULL                COMMENT '月薪',
  PRIMARY KEY (id)
) COMMENT = '员工';

-- 客户：type 1 医院，2 经销商
CREATE TABLE customer (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT      COMMENT '客户编号',
  name       VARCHAR(50)  NOT NULL                     COMMENT '客户名称',
  type       TINYINT      NOT NULL DEFAULT 1           COMMENT '1 医院 2 经销商',
  city       VARCHAR(20)  NOT NULL                     COMMENT '城市',
  contact    VARCHAR(20)  NULL                         COMMENT '联系人',
  phone      VARCHAR(20)  NULL                         COMMENT '联系电话',
  created_at DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '创建时间',
  PRIMARY KEY (id)
) COMMENT = '客户';

CREATE TABLE category (
  id   INT UNSIGNED NOT NULL AUTO_INCREMENT COMMENT '分类编号',
  name VARCHAR(20)  NOT NULL                COMMENT '分类名称',
  PRIMARY KEY (id)
) COMMENT = '产品分类';

CREATE TABLE product (
  id          INT UNSIGNED  NOT NULL AUTO_INCREMENT      COMMENT '产品编号',
  code        VARCHAR(20)   NOT NULL                     COMMENT '产品编码',
  name        VARCHAR(50)   NOT NULL                     COMMENT '产品名称',
  category_id INT UNSIGNED  NOT NULL                     COMMENT '分类编号',
  price       DECIMAL(10,2) NOT NULL                     COMMENT '单价',
  stock       INT           NOT NULL DEFAULT 0           COMMENT '库存',
  is_active   BOOL          NOT NULL DEFAULT 1           COMMENT '是否在售',
  created_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '创建时间',
  PRIMARY KEY (id)
) COMMENT = '产品';

-- 订单：status 0 新建，1 已付款，2 已发货，3 已完成，4 已取消
CREATE TABLE orders (
  id           INT UNSIGNED  NOT NULL AUTO_INCREMENT COMMENT '订单编号',
  order_no     VARCHAR(20)   NOT NULL                COMMENT '订单号',
  customer_id  INT UNSIGNED  NOT NULL                COMMENT '客户编号',
  employee_id  INT UNSIGNED  NOT NULL                COMMENT '销售员的员工编号',
  order_time   DATETIME      NOT NULL                COMMENT '下单时间',
  status       TINYINT       NOT NULL DEFAULT 0      COMMENT '0 新建 1 已付款 2 已发货 3 已完成 4 已取消',
  amount       DECIMAL(12,2) NOT NULL DEFAULT 0      COMMENT '订单金额',
  need_invoice BOOL          NOT NULL DEFAULT 1      COMMENT '是否需要发票',
  remark       VARCHAR(200)  NULL                    COMMENT '备注',
  created_at   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '创建时间',
  updated_at   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP COMMENT '修改时间',
  PRIMARY KEY (id)
) COMMENT = '订单';

-- 订单明细：price 是下单时的单价（经销商九五折），不随产品表改价而变
CREATE TABLE order_item (
  id         INT UNSIGNED  NOT NULL AUTO_INCREMENT COMMENT '明细编号',
  order_id   INT UNSIGNED  NOT NULL                COMMENT '订单编号',
  product_id INT UNSIGNED  NOT NULL                COMMENT '产品编号',
  quantity   INT           NOT NULL                COMMENT '数量',
  price      DECIMAL(10,2) NOT NULL                COMMENT '下单时的单价',
  PRIMARY KEY (id)
) COMMENT = '订单明细';

INSERT INTO dept (id, name, parent_id) VALUES
  (1, '总经理办公室', NULL),
  (2, '销售部', 1),
  (3, '华东区', 2),
  (4, '华南区', 2),
  (5, '华北区', 2),
  (6, '财务部', 1);

INSERT INTO employee (id, name, dept_id, manager_id, phone, hire_date, salary) VALUES
  (1, '王建国', 1, NULL, '13800000001', '2015-03-01', 38000),
  (2, '李明', 2, 1, '13800000002', '2016-07-15', 26000),
  (3, '张伟', 3, 2, '13800000003', '2018-04-09', 16000),
  (4, '刘洋', 3, 3, '13800000004', '2021-09-01', 11000),
  (5, '陈静', 3, 3, '13800000005', '2023-02-20', 9000),
  (6, '赵磊', 4, 2, '13800000006', '2019-06-03', 15000),
  (7, '孙丽', 4, 6, '13800000007', '2022-11-14', 10000),
  (8, '周杰', 5, 2, '13800000008', '2020-05-18', 14500),
  (9, '吴芳', 5, 8, NULL, '2024-08-05', 8500),
  (10, '郑红', 6, 1, '13800000010', '2017-01-10', 18000);

INSERT INTO customer (id, name, type, city, contact, phone) VALUES
  (1, '上海市第一人民医院', 1, '上海', '黄主任', '021-63240090'),
  (2, '杭州市中医院', 1, '杭州', '林科长', '0571-85827888'),
  (3, '南京鼓楼医院', 1, '南京', '许主任', NULL),
  (4, '苏州华康医疗器械有限公司', 2, '苏州', '钱经理', '0512-65201234'),
  (5, '广州市妇幼保健院', 1, '广州', '何主任', '020-38076000'),
  (6, '深圳瑞安医疗设备有限公司', 2, '深圳', '邓经理', '0755-83456789'),
  (7, '厦门大学附属医院', 1, '厦门', '蔡科长', NULL),
  (8, '北京协和社区卫生服务中心', 1, '北京', '马主任', '010-65295678'),
  (9, '天津康泰医疗器械公司', 2, '天津', '冯经理', '022-23456789'),
  (10, '济南市立医院', 1, '济南', NULL, NULL),
  (11, '合肥安康诊所', 1, '合肥', '姚医生', '0551-62345678'),
  (12, '宁波海诚医疗科技公司', 2, '宁波', '潘经理', NULL);

INSERT INTO category (id, name) VALUES
  (1, '主机'),
  (2, '探头'),
  (3, '耗材');

INSERT INTO product (id, code, name, category_id, price, stock, is_active) VALUES
  (1, 'HOST-P50', '便携彩超主机 P50', 1, '168000.00', 5, 1),
  (2, 'HOST-T80', '台式彩超主机 T80', 1, '398000.00', 2, 1),
  (3, 'HOST-V30', '兽用彩超主机 V30', 1, '88000.00', 3, 1),
  (4, 'HOST-B10', '黑白超主机 B10', 1, '35000.00', 0, 0),
  (5, 'PRB-C5-2', '凸阵探头 C5-2', 2, '12800.00', 20, 1),
  (6, 'PRB-L12-4', '线阵探头 L12-4', 2, '15600.00', 12, 1),
  (7, 'PRB-P4-2', '相控阵探头 P4-2', 2, '18900.00', 6, 1),
  (8, 'PRB-E8-4', '腔内探头 E8-4', 2, '14200.00', 8, 1),
  (9, 'PRB-V6-2', '容积探头 V6-2', 2, '32000.00', 2, 1),
  (10, 'CON-GEL-250', '耦合剂 250ml', 3, '35.50', 500, 1),
  (11, 'CON-GEL-5L', '耦合剂 5L', 3, '168.00', 80, 1),
  (12, 'CON-PAPER', '热敏打印纸', 3, '45.00', 300, 1),
  (13, 'CON-COVER', '探头保护套（100只）', 3, '260.00', 120, 1),
  (14, 'CON-WIPE', '探头消毒湿巾', 3, '58.00', 200, 1),
  (15, 'CON-BAG', '便携主机收纳包', 3, '880.00', 15, 1);

INSERT INTO orders (id, order_no, customer_id, employee_id, order_time, status, amount, need_invoice, remark) VALUES
  (1, 'SO20260703001', 5, 7, '2026-07-03 15:47:00', 3, 52400.00, 1, '加急'),
  (2, 'SO20260711002', 3, 5, '2026-07-11 13:01:00', 3, 31580.00, 1, '送货前电话联系'),
  (3, 'SO20260713003', 9, 9, '2026-07-13 15:32:00', 3, 19997.00, 0, '送货前电话联系'),
  (4, 'SO20260719004', 4, 3, '2026-07-19 17:56:00', 3, 24035.00, 1, '发票随货'),
  (5, 'SO20260729005', 8, 9, '2026-07-29 15:42:00', 3, 31800.00, 1, NULL),
  (6, 'SO20260731006', 5, 7, '2026-07-31 09:09:00', 3, 45900.00, 1, '加急'),
  (7, 'SO20260809007', 8, 9, '2026-08-09 17:42:00', 3, 5230.00, 1, '加急'),
  (8, 'SO20260815008', 9, 9, '2026-08-15 11:27:00', 3, 27170.00, 1, NULL),
  (9, 'SO20260821009', 4, 5, '2026-08-21 11:28:00', 4, 39140.00, 0, '送货前电话联系'),
  (10, 'SO20260824010', 4, 3, '2026-08-24 09:48:00', 3, 37957.20, 1, '发票随货'),
  (11, 'SO20260831011', 3, 5, '2026-08-31 16:37:00', 3, 174510.00, 1, NULL),
  (12, 'SO20260909012', 10, 9, '2026-09-09 15:24:00', 3, 40780.00, 1, NULL),
  (13, 'SO20260913013', 1, 4, '2026-09-13 09:01:00', 3, 22955.00, 1, '加急'),
  (14, 'SO20260918014', 10, 8, '2026-09-18 17:13:00', 3, 9510.00, 1, NULL),
  (15, 'SO20260924015', 4, 5, '2026-09-24 09:41:00', 3, 29260.00, 1, '发票随货'),
  (16, 'SO20261003016', 1, 3, '2026-10-03 12:50:00', 3, 33100.00, 1, '加急'),
  (17, 'SO20261005017', 9, 9, '2026-10-05 15:19:00', 3, 33677.00, 1, NULL),
  (18, 'SO20261014018', 6, 7, '2026-10-14 10:33:00', 3, 15494.40, 0, NULL),
  (19, 'SO20261020019', 8, 9, '2026-10-20 17:50:00', 3, 32860.00, 1, NULL),
  (20, 'SO20261027020', 10, 9, '2026-10-27 12:36:00', 3, 401610.00, 1, NULL),
  (21, 'SO20261029021', 7, 6, '2026-10-29 09:48:00', 4, 34855.00, 1, NULL),
  (22, 'SO20261106022', 6, 6, '2026-11-06 13:04:00', 3, 764.70, 0, NULL),
  (23, 'SO20261110023', 1, 4, '2026-11-10 10:43:00', 3, 21880.00, 1, NULL),
  (24, 'SO20261120024', 10, 8, '2026-11-20 16:27:00', 0, 18875.00, 1, '发票随货'),
  (25, 'SO20261124025', 7, 6, '2026-11-24 14:18:00', 0, 8850.00, 1, NULL),
  (26, 'SO20261128026', 9, 8, '2026-11-28 11:39:00', 0, 20710.00, 0, '加急'),
  (27, 'SO20261206027', 10, 8, '2026-12-06 15:24:00', 2, 398900.00, 1, NULL),
  (28, 'SO20261214028', 9, 8, '2026-12-14 17:25:00', 1, 62510.00, 1, NULL),
  (29, 'SO20261220029', 6, 6, '2026-12-20 10:53:00', 1, 39002.20, 0, '发票随货'),
  (30, 'SO20261222030', 4, 4, '2026-12-22 12:43:00', 1, 11590.00, 0, NULL);

INSERT INTO order_item (id, order_id, product_id, quantity, price) VALUES
  (1, 1, 6, 2, 15600.00),
  (2, 1, 11, 50, 168.00),
  (3, 1, 5, 1, 12800.00),
  (4, 2, 11, 100, 168.00),
  (5, 2, 14, 10, 58.00),
  (6, 2, 8, 1, 14200.00),
  (7, 3, 13, 50, 247.00),
  (8, 3, 12, 100, 42.75),
  (9, 3, 10, 100, 33.72),
  (10, 4, 12, 100, 42.75),
  (11, 4, 13, 20, 247.00),
  (12, 4, 6, 1, 14820.00),
  (13, 5, 14, 100, 58.00),
  (14, 5, 13, 100, 260.00),
  (15, 6, 13, 20, 260.00),
  (16, 6, 14, 50, 58.00),
  (17, 6, 7, 2, 18900.00),
  (18, 7, 10, 100, 35.50),
  (19, 7, 11, 10, 168.00),
  (20, 8, 13, 50, 247.00),
  (21, 8, 6, 1, 14820.00),
  (22, 9, 6, 1, 14820.00),
  (23, 9, 5, 2, 12160.00),
  (24, 10, 10, 10, 33.72),
  (25, 10, 11, 50, 159.60),
  (26, 10, 6, 2, 14820.00),
  (27, 11, 1, 1, 168000.00),
  (28, 11, 14, 100, 58.00),
  (29, 11, 10, 20, 35.50),
  (30, 12, 14, 10, 58.00),
  (31, 12, 8, 1, 14200.00),
  (32, 12, 13, 100, 260.00),
  (33, 13, 11, 50, 168.00),
  (34, 13, 10, 10, 35.50),
  (35, 13, 8, 1, 14200.00),
  (36, 14, 11, 20, 168.00),
  (37, 14, 13, 10, 260.00),
  (38, 14, 10, 100, 35.50),
  (39, 15, 5, 2, 12160.00),
  (40, 15, 13, 20, 247.00),
  (41, 16, 7, 1, 18900.00),
  (42, 16, 14, 100, 58.00),
  (43, 16, 11, 50, 168.00),
  (44, 17, 7, 1, 17955.00),
  (45, 17, 10, 100, 33.72),
  (46, 17, 13, 50, 247.00),
  (47, 18, 10, 20, 33.72),
  (48, 18, 6, 1, 14820.00),
  (49, 19, 7, 1, 18900.00),
  (50, 19, 5, 1, 12800.00),
  (51, 19, 14, 20, 58.00),
  (52, 20, 10, 20, 35.50),
  (53, 20, 2, 1, 398000.00),
  (54, 20, 14, 50, 58.00),
  (55, 21, 7, 1, 18900.00),
  (56, 21, 6, 1, 15600.00),
  (57, 21, 10, 10, 35.50),
  (58, 22, 10, 10, 33.72),
  (59, 22, 12, 10, 42.75),
  (60, 23, 11, 100, 168.00),
  (61, 23, 14, 10, 58.00),
  (62, 23, 12, 100, 45.00),
  (63, 24, 14, 50, 58.00),
  (64, 24, 10, 50, 35.50),
  (65, 24, 8, 1, 14200.00),
  (66, 25, 12, 10, 45.00),
  (67, 25, 11, 50, 168.00),
  (68, 26, 7, 1, 17955.00),
  (69, 26, 14, 50, 55.10),
  (70, 27, 12, 20, 45.00),
  (71, 27, 2, 1, 398000.00),
  (72, 28, 8, 1, 13490.00),
  (73, 28, 5, 2, 12160.00),
  (74, 28, 13, 100, 247.00),
  (75, 29, 14, 50, 55.10),
  (76, 29, 10, 10, 33.72),
  (77, 29, 7, 2, 17955.00),
  (78, 30, 12, 20, 42.75),
  (79, 30, 11, 50, 159.60),
  (80, 30, 14, 50, 55.10);

-- 检查：每张表的行数
SELECT 'dept' AS 表名, COUNT(*) AS 行数 FROM dept
UNION ALL SELECT 'employee', COUNT(*) FROM employee
UNION ALL SELECT 'customer', COUNT(*) FROM customer
UNION ALL SELECT 'category', COUNT(*) FROM category
UNION ALL SELECT 'product', COUNT(*) FROM product
UNION ALL SELECT 'orders', COUNT(*) FROM orders
UNION ALL SELECT 'order_item', COUNT(*) FROM order_item;
