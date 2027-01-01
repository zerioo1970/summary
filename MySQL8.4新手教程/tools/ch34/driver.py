"""MySQL 8.4 双连接隔离级别演示；由 tools/mysql_driver.sh 启动。"""
import os, subprocess, tempfile, time
MYSQL = os.environ['MYSQL_BIN']
BASE = [MYSQL, '-uroot', '-h127.0.0.1', '--batch', '--raw', '--skip-column-names']
ENV = dict(os.environ)

def run(sql):
    return subprocess.run(BASE, input=sql, text=True, capture_output=True, env=ENV, check=True).stdout.strip()

def pair(title, a_sql, b_sql):
    print(f'\n=== {title} ===')
    a = subprocess.Popen(BASE, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                         text=True, env=ENV)
    a.stdin.write(a_sql); a.stdin.close()
    time.sleep(0.4)
    b = subprocess.run(BASE, input=b_sql, text=True, capture_output=True, env=ENV, check=True)
    out_a = a.stdout.read().strip(); err_a = a.stderr.read().strip(); rc = a.wait()
    if rc: raise RuntimeError(err_a)
    print('[连接 A]\n' + out_a)
    print('[连接 B]\n' + b.stdout.strip())

run("""DROP DATABASE IF EXISTS ch34_test; CREATE DATABASE ch34_test; USE ch34_test;
CREATE TABLE product(id INT PRIMARY KEY, price INT NOT NULL) ENGINE=InnoDB;
INSERT INTO product VALUES(1,100),(2,200);""")
print('version/default =', run("SELECT VERSION(), @@transaction_isolation"))

pair('READ UNCOMMITTED：脏读', """USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
START TRANSACTION; UPDATE product SET price=90 WHERE id=1;
SELECT 'A未提交',price FROM product WHERE id=1; SELECT SLEEP(1.2); ROLLBACK;
SELECT 'A回滚后',price FROM product WHERE id=1;""", """USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
SELECT 'B读到',price FROM product WHERE id=1;""")

pair('READ COMMITTED：不可重复读', """USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL READ COMMITTED; START TRANSACTION;
SELECT 'A第一次',price FROM product WHERE id=1; SELECT SLEEP(1.2);
SELECT 'A第二次',price FROM product WHERE id=1; COMMIT;""", """USE ch34_test;
UPDATE product SET price=120 WHERE id=1; SELECT 'B已提交',price FROM product WHERE id=1;""")

pair('REPEATABLE READ：快照保持不变', """USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL REPEATABLE READ; START TRANSACTION;
SELECT 'A第一次',price FROM product WHERE id=1; SELECT SLEEP(1.2);
SELECT 'A第二次',price FROM product WHERE id=1; COMMIT;
SELECT 'A提交后',price FROM product WHERE id=1;""", """USE ch34_test;
UPDATE product SET price=130 WHERE id=1; SELECT 'B已提交',price FROM product WHERE id=1;""")

pair('REPEATABLE READ：快照读不出现幻行', """USE ch34_test;
SET SESSION TRANSACTION ISOLATION LEVEL REPEATABLE READ; START TRANSACTION;
SELECT 'A第一次',COUNT(*) FROM product WHERE price>=150; SELECT SLEEP(1.2);
SELECT 'A第二次',COUNT(*) FROM product WHERE price>=150; COMMIT;
SELECT 'A提交后',COUNT(*) FROM product WHERE price>=150;""", """USE ch34_test;
INSERT INTO product VALUES(3,180); SELECT 'B已插入',COUNT(*) FROM product WHERE price>=150;""")

print('\n四级名称可设置 =')
for level in ['READ UNCOMMITTED','READ COMMITTED','REPEATABLE READ','SERIALIZABLE']:
    print(level, '=>', run(f"SET SESSION TRANSACTION ISOLATION LEVEL {level}; SELECT @@transaction_isolation;"))
