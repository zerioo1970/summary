run(){ echo "################ $1"; shift; env "$@" CH=ch07 TESTS=/projects/sandbox/.tools/t06.sh LOGN=${LOGN:-0} NORELOAD=1 bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -a -v "^--- app.log\|^== 没有 code\|缺少 code"; }
LOGN=30 run 正常 WHO='张三（zhangsan）,李四（lisi）,王五（wangwu）,孙七（sunqi）'
run 练习 PRE=/projects/sandbox/.tools/pre/7ans.sh WHO='张三（zhangsan）,李四（lisi）,王五（wangwu）'
