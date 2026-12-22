MPRE=/projects/sandbox/.tools/pre/7m1.sh NOSITE=1 MLOGN=0 bash /projects/sandbox/.tools/tm.sh /dev/stdin <<'X'
CH=ch07 TESTS=/projects/sandbox/.tools/t06.sh LOGN=30 NORELOAD=1 WHO='李四（lisi）' bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -a "^200\|^500\|^404\|4/5\|5/5"
X
MPRE=/projects/sandbox/.tools/pre/7m2.sh NOSITE=1 MLOGN=0 bash /projects/sandbox/.tools/tm.sh /dev/stdin <<'X'
CH=ch07 TESTS=/projects/sandbox/.tools/t06.sh LOGN=30 NORELOAD=1 WHO='孙七（sunqi）' bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -a "^200\|^500\|^404\|4/5\|5/5\|fail"
X
