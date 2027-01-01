"""生成示例库脚本 code/sql/00-reset-shop.sql。订单数据用固定的随机种子生成，每次运行结果相同。
用法：python3 tools/gen_shop.py"""
import random, pathlib, datetime
from decimal import Decimal
random.seed(2026)
out = pathlib.Path(__file__).resolve().parent.parent / 'code/sql/00-reset-shop.sql'

dept = [(1, '总经理办公室', None), (2, '销售部', 1), (3, '华东区', 2), (4, '华南区', 2), (5, '华北区', 2), (6, '财务部', 1)]
# id, 姓名, 部门, 上级, 电话, 入职日期, 月薪
emp = [(1, '王建国', 1, None, '13800000001', '2015-03-01', 38000), (2, '李明', 2, 1, '13800000002', '2016-07-15', 26000),
       (3, '张伟', 3, 2, '13800000003', '2018-04-09', 16000), (4, '刘洋', 3, 3, '13800000004', '2021-09-01', 11000),
       (5, '陈静', 3, 3, '13800000005', '2023-02-20', 9000), (6, '赵磊', 4, 2, '13800000006', '2019-06-03', 15000),
       (7, '孙丽', 4, 6, '13800000007', '2022-11-14', 10000), (8, '周杰', 5, 2, '13800000008', '2020-05-18', 14500),
       (9, '吴芳', 5, 8, None, '2024-08-05', 8500), (10, '郑红', 6, 1, '13800000010', '2017-01-10', 18000)]
# id, 名称, 类型(1 医院 2 经销商), 城市, 联系人, 电话, 负责的区域(用来选销售员)
cust = [(1, '上海市第一人民医院', 1, '上海', '黄主任', '021-63240090', 3), (2, '杭州市中医院', 1, '杭州', '林科长', '0571-85827888', 3),
        (3, '南京鼓楼医院', 1, '南京', '许主任', None, 3), (4, '苏州华康医疗器械有限公司', 2, '苏州', '钱经理', '0512-65201234', 3),
        (5, '广州市妇幼保健院', 1, '广州', '何主任', '020-38076000', 4), (6, '深圳瑞安医疗设备有限公司', 2, '深圳', '邓经理', '0755-83456789', 4),
        (7, '厦门大学附属医院', 1, '厦门', '蔡科长', None, 4), (8, '北京协和社区卫生服务中心', 1, '北京', '马主任', '010-65295678', 5),
        (9, '天津康泰医疗器械公司', 2, '天津', '冯经理', '022-23456789', 5), (10, '济南市立医院', 1, '济南', None, None, 5),
        (11, '合肥安康诊所', 1, '合肥', '姚医生', '0551-62345678', 3), (12, '宁波海诚医疗科技公司', 2, '宁波', '潘经理', None, 3)]
cat = [(1, '主机'), (2, '探头'), (3, '耗材')]
# id, 编码, 名称, 分类, 单价, 库存, 是否在售
prod = [(1, 'HOST-P50', '便携彩超主机 P50', 1, '168000.00', 5, 1), (2, 'HOST-T80', '台式彩超主机 T80', 1, '398000.00', 2, 1),
        (3, 'HOST-V30', '兽用彩超主机 V30', 1, '88000.00', 3, 1), (4, 'HOST-B10', '黑白超主机 B10', 1, '35000.00', 0, 0),
        (5, 'PRB-C5-2', '凸阵探头 C5-2', 2, '12800.00', 20, 1), (6, 'PRB-L12-4', '线阵探头 L12-4', 2, '15600.00', 12, 1),
        (7, 'PRB-P4-2', '相控阵探头 P4-2', 2, '18900.00', 6, 1), (8, 'PRB-E8-4', '腔内探头 E8-4', 2, '14200.00', 8, 1),
        (9, 'PRB-V6-2', '容积探头 V6-2', 2, '32000.00', 2, 1), (10, 'CON-GEL-250', '耦合剂 250ml', 3, '35.50', 500, 1),
        (11, 'CON-GEL-5L', '耦合剂 5L', 3, '168.00', 80, 1), (12, 'CON-PAPER', '热敏打印纸', 3, '45.00', 300, 1),
        (13, 'CON-COVER', '探头保护套（100只）', 3, '260.00', 120, 1), (14, 'CON-WIPE', '探头消毒湿巾', 3, '58.00', 200, 1),
        (15, 'CON-BAG', '便携主机收纳包', 3, '880.00', 15, 1)]
price = {p[0]: Decimal(p[4]) for p in prod}
sales = {3: [3, 4, 5], 4: [6, 7], 5: [8, 9]}
# 30 张订单：客户 11、12 没有订单；产品 3、4、15 没有人买过（第 22 章找「没卖出去的产品」）
orders, items = [], []
start = datetime.datetime(2026, 7, 1, 9, 0)
counts = [3] * 20 + [2] * 10  # 每张订单几条明细，合计 80
random.shuffle(counts)
for oid in range(1, 31):
    c = cust[random.choice(range(10))]
    e = random.choice(sales[c[6]])
    t = start + datetime.timedelta(days=int((oid - 1) * 6 + random.randint(0, 4)), hours=random.randint(0, 8), minutes=random.randint(0, 59))
    status = 3 if t < datetime.datetime(2026, 11, 15) else random.choice([0, 1, 1, 2])
    if oid in (9, 21): status = 4
    n = counts[oid - 1]
    pool = [5, 6, 7, 8, 10, 11, 12, 13, 14] + ([1, 2, 9] if random.random() < 0.35 else [])
    chosen = random.sample(pool, n)
    disc = Decimal('0.95') if c[2] == 2 else Decimal('1')  # 经销商九五折：订单明细里存下单时的单价
    amt = Decimal('0')
    for pid in chosen:
        q = random.choice([1, 1, 2]) if pid in (1, 2, 9) or pid <= 9 else random.choice([10, 20, 50, 100])
        pr = (price[pid] * disc).quantize(Decimal('0.01'))
        items.append((len(items) + 1, oid, pid, q, pr))
        amt += pr * q
    inv = 1 if c[2] == 1 else random.choice([0, 1])
    remark = random.choice([None, None, None, '加急', '送货前电话联系', '发票随货'])
    orders.append((oid, f'SO{t:%Y%m%d}{oid:03d}', c[0], e, t, status, amt, inv, remark))
assert len(items) == 80, len(items)

def q(v):
    if v is None: return 'NULL'
    if isinstance(v, (int, Decimal)): return str(v)
    if isinstance(v, datetime.datetime): return f"'{v:%Y-%m-%d %H:%M:%S}'"
    return "'" + str(v).replace("'", "''") + "'"
def rows(rs): return ',\n'.join('  (' + ', '.join(q(v) for v in r) + ')' for r in rs)

sql = f"""-- MySQL 8.4 新手教程 示例库 shop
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
{rows(dept)};

INSERT INTO employee (id, name, dept_id, manager_id, phone, hire_date, salary) VALUES
{rows(emp)};

INSERT INTO customer (id, name, type, city, contact, phone) VALUES
{rows([c[:6] for c in cust])};

INSERT INTO category (id, name) VALUES
{rows(cat)};

INSERT INTO product (id, code, name, category_id, price, stock, is_active) VALUES
{rows(prod)};

INSERT INTO orders (id, order_no, customer_id, employee_id, order_time, status, amount, need_invoice, remark) VALUES
{rows(orders)};

INSERT INTO order_item (id, order_id, product_id, quantity, price) VALUES
{rows(items)};

-- 检查：每张表的行数
SELECT 'dept' AS 表名, COUNT(*) AS 行数 FROM dept
UNION ALL SELECT 'employee', COUNT(*) FROM employee
UNION ALL SELECT 'customer', COUNT(*) FROM customer
UNION ALL SELECT 'category', COUNT(*) FROM category
UNION ALL SELECT 'product', COUNT(*) FROM product
UNION ALL SELECT 'orders', COUNT(*) FROM orders
UNION ALL SELECT 'order_item', COUNT(*) FROM order_item;
"""
out.write_text(sql, encoding='utf-8')
print(out, len(sql.splitlines()), '行')
