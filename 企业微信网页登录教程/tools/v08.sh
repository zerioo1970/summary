run(){ echo "################ $1"; shift; env "$@" CH=ch08 LOGN=0 bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -a -v "^--- app.log"; }
run 重新打开 TESTS=/projects/sandbox/.tools/t08.sh NOSHOT=1
run 不去掉code PRE=/projects/sandbox/.tools/pre/8a.sh TESTS=/projects/sandbox/.tools/t08.sh CASES=reload
run 生产环境 PRE=/projects/sandbox/.tools/pre/8b.sh TESTS=/projects/sandbox/.tools/t08p.sh
