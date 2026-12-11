-- init/01-schema.sql：只在数据卷第一次初始化时执行
CREATE TABLE products (
  id    INT PRIMARY KEY AUTO_INCREMENT,
  code  VARCHAR(20)   NOT NULL UNIQUE,
  name  VARCHAR(100)  NOT NULL,
  price DECIMAL(10,2) NOT NULL
);

INSERT INTO products (code, name, price) VALUES
  ('P-001', '彩超主机 X5',   680000.00),
  ('P-002', '凸阵探头 C5-1',  45000.00),
  ('P-003', '耦合剂 250ml',      18.50);
