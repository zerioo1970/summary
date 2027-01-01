-- code/sql/01-create-invoice-demo.sql
-- 建练习库 invoice_demo：票夹、发票、使用记录三张表和示例数据。
-- 可以重复执行：每次先删掉整个库再重建，练习中改乱了的数据会恢复原样。
DROP DATABASE IF EXISTS invoice_demo;
CREATE DATABASE invoice_demo CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE invoice_demo;

-- 票夹：每个员工自己建的分类，比如「差旅费」「办公用品」
CREATE TABLE invoice_folder (
  folder_id   INT          NOT NULL AUTO_INCREMENT,
  submit_by   VARCHAR(30)  NOT NULL COMMENT '员工账号',
  folder_name VARCHAR(50)  NOT NULL COMMENT '票夹名称',
  PRIMARY KEY (folder_id),
  UNIQUE KEY uk_folder (submit_by, folder_name)
);

-- 进项发票
CREATE TABLE input_invoice (
  invoice_id   INT           NOT NULL AUTO_INCREMENT,
  invoice_no   VARCHAR(20)   NOT NULL COMMENT '发票号码',
  invoice_date DATE          NOT NULL COMMENT '开票日期',
  amount       DECIMAL(12,2) NOT NULL COMMENT '价税合计',
  seller_name  VARCHAR(100)  NOT NULL COMMENT '销售方名称',
  folder_name  VARCHAR(50)   NULL     COMMENT '所在票夹，NULL 表示没放进票夹',
  submit_by    VARCHAR(30)   NOT NULL COMMENT '提交人账号',
  apply_status TINYINT       NOT NULL DEFAULT 0 COMMENT '0 未使用，1 已使用',
  remark       VARCHAR(200)  NULL     COMMENT '备注',
  created_at   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '录入时间',
  PRIMARY KEY (invoice_id),
  UNIQUE KEY uk_invoice_no (invoice_no),
  KEY ix_submit (submit_by, apply_status, folder_name)
);

-- 发票使用记录：标记为已使用时写一条
CREATE TABLE invoice_use_log (
  log_id     INT          NOT NULL AUTO_INCREMENT,
  invoice_id INT          NOT NULL,
  used_by    VARCHAR(30)  NOT NULL COMMENT '操作人账号',
  purpose    VARCHAR(100) NOT NULL COMMENT '用途，比如报销单号',
  used_at    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (log_id),
  KEY ix_invoice (invoice_id)
);

INSERT INTO invoice_folder (submit_by, folder_name) VALUES
  ('zhangsan', '差旅费'), ('zhangsan', '办公用品'), ('zhangsan', '招待费'),
  ('lisi', '差旅费');

INSERT INTO input_invoice
  (invoice_no, invoice_date, amount, seller_name, folder_name, submit_by, apply_status, remark, created_at) VALUES
  ('25310001', '2026-11-03',  368.00, '上海虹桥宾馆有限公司',   '差旅费',   'zhangsan', 0, '上海出差住宿',  '2026-11-05 09:12:00'),
  ('25310002', '2026-11-04',  553.00, '中国东方航空股份有限公司', '差旅费',   'zhangsan', 0, NULL,            '2026-11-05 09:15:00'),
  ('25310003', '2026-11-10',   86.50, '得力办公用品有限公司',   '办公用品', 'zhangsan', 0, '打印纸两箱',    '2026-11-11 14:20:00'),
  ('25310004', '2026-11-12', 1280.00, '南京金陵饭店有限公司',   '招待费',   'zhangsan', 1, '客户来访晚餐',  '2026-11-13 10:02:00'),
  ('25310005', '2026-11-20',  245.00, '滴滴出行科技有限公司',   '差旅费',   'zhangsan', 0, NULL,            '2026-11-21 08:40:00'),
  ('25310006', '2026-12-01',  139.90, '京东商城',               '办公用品', 'zhangsan', 0, '键盘',          '2026-12-02 16:30:00'),
  ('25310007', '2026-12-03',  420.00, '杭州西湖国宾馆',         NULL,       'zhangsan', 0, '还没分类',      '2026-12-04 11:05:00'),
  ('25310008', '2026-12-08',  960.00, '中国国际航空股份有限公司', '差旅费',   'lisi',     0, '北京出差',      '2026-12-09 09:00:00'),
  ('25310009', '2026-12-09',  312.00, '北京饭店',               '差旅费',   'lisi',     0, NULL,            '2026-12-10 09:30:00'),
  ('25310010', '2026-12-15',   58.00, '得力办公用品有限公司',   '办公用品', 'zhangsan', 0, '文件夹',        '2026-12-16 13:45:00');

INSERT INTO invoice_use_log (invoice_id, used_by, purpose, used_at) VALUES
  (4, 'zhangsan', '报销单 BX2026110021', '2026-11-15 17:20:00');
