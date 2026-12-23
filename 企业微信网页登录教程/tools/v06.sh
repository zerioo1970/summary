run(){ echo "################ $1"; shift; env "$@" CH=ch06 TESTS=/projects/sandbox/.tools/t06.sh LOGN=0 bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -a -v "^--- app.log\|^== 没有 code\|缺少 code"; }
run 正常 X=1
run 域名不对 WHO='张三（zhangsan）' NORELOAD=1 RU=http://127.0.0.1:5080/api/me
run Secret错 PRE=/projects/sandbox/.tools/pre/5a.sh WHO='张三（zhangsan）' NORELOAD=1
run 不判断userid PRE=/projects/sandbox/.tools/pre/6a.sh WHO='公司外部人员（不是企业成员）'
run 练习1 PRE=/projects/sandbox/.tools/pre/6ans.sh WHO='张三（zhangsan）'
run 练习1域名 PRE=/projects/sandbox/.tools/pre/6ans.sh WHO='张三（zhangsan）' NORELOAD=1 RU=http://127.0.0.1:5080/api/me
