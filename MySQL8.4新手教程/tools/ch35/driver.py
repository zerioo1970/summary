"""MySQL 8.4 双连接锁等待、1205、1213 演示。"""
import os, subprocess, time, re
MYSQL=os.environ['MYSQL_BIN']; ENV=dict(os.environ)
BASE=[MYSQL,'-uroot','-h127.0.0.1','--batch','--raw','--skip-column-names']
def call(sql, timeout=20):
 return subprocess.run(BASE,input=sql,text=True,capture_output=True,env=ENV,timeout=timeout)
def show(label,p):
 out=(p.stdout+p.stderr).strip(); print(f'[{label}] rc={p.returncode}\n{out}')
def concurrent(title,a_sql,b_sql,delay=.25):
 print(f'\n=== {title} ===')
 a=subprocess.Popen(BASE,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,env=ENV)
 a.stdin.write(a_sql); a.stdin.close(); time.sleep(delay)
 started=time.monotonic(); b=call(b_sql); elapsed=time.monotonic()-started
 ao=a.stdout.read(); ae=a.stderr.read(); a.wait()
 show('连接 A',subprocess.CompletedProcess(BASE,a.returncode,ao,ae)); show(f'连接 B，耗时 {elapsed:.2f}s',b)

call("""DROP DATABASE IF EXISTS ch35_test; CREATE DATABASE ch35_test; USE ch35_test;
CREATE TABLE stock(id INT PRIMARY KEY, quantity INT NOT NULL) ENGINE=InnoDB;
INSERT INTO stock VALUES(1,10),(2,20);""")
print('version =',call('SELECT VERSION()').stdout.strip())

concurrent('FOR UPDATE：B 等 A 提交后成功',"""USE ch35_test; START TRANSACTION;
SELECT 'A已锁定',quantity FROM stock WHERE id=1 FOR UPDATE;
SELECT SLEEP(1.2); UPDATE stock SET quantity=quantity-1 WHERE id=1; COMMIT;
SELECT 'A提交',quantity FROM stock WHERE id=1;""","""USE ch35_test;
UPDATE stock SET quantity=quantity+5 WHERE id=1;
SELECT 'B完成',quantity FROM stock WHERE id=1;""")

concurrent('1205：锁等待超过 1 秒',"""USE ch35_test; START TRANSACTION;
UPDATE stock SET quantity=quantity WHERE id=1; SELECT 'A持锁',quantity FROM stock WHERE id=1;
SELECT SLEEP(2.0); COMMIT;""","""USE ch35_test; SET SESSION innodb_lock_wait_timeout=1;
UPDATE stock SET quantity=99 WHERE id=1;""")

print('\n=== 1213：相反顺序形成死锁 ===')
a_sql="""USE ch35_test; START TRANSACTION; UPDATE stock SET quantity=quantity WHERE id=1;
SELECT 'A锁1'; SELECT SLEEP(0.8); UPDATE stock SET quantity=quantity WHERE id=2; COMMIT; SELECT 'A结束';"""
b_sql="""USE ch35_test; START TRANSACTION; UPDATE stock SET quantity=quantity WHERE id=2;
SELECT 'B锁2'; SELECT SLEEP(0.8); UPDATE stock SET quantity=quantity WHERE id=1; COMMIT; SELECT 'B结束';"""
a=subprocess.Popen(BASE,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,env=ENV)
a.stdin.write(a_sql); a.stdin.close(); time.sleep(.2)
b=subprocess.Popen(BASE,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True,env=ENV)
b.stdin.write(b_sql); b.stdin.close()
ao=a.stdout.read(); ae=a.stderr.read(); a.wait()
bo=b.stdout.read(); be=b.stderr.read(); b.wait()
show('连接 A',subprocess.CompletedProcess(BASE,a.returncode,ao,ae)); show('连接 B',subprocess.CompletedProcess(BASE,b.returncode,bo,be))

status=call('SHOW ENGINE INNODB STATUS').stdout
m=re.search(r'LATEST DETECTED DEADLOCK.*?(?=\n------------\nTRANSACTIONS)',status,re.S)
excerpt=m.group(0) if m else '未找到死锁段'
lines=[x for x in excerpt.splitlines() if ('TRANSACTION' in x or 'WAITING FOR THIS LOCK' in x or 'WE ROLL BACK TRANSACTION' in x or 'RECORD LOCKS' in x)]
print('\n=== SHOW ENGINE INNODB STATUS 摘要 ===')
print('\n'.join(lines[:16]))
