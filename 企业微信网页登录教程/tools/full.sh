q(){ curl -s -w " [%{http_code}]" "localhost:5080$1" | head -c 220; echo; }
export -f q
for ch in ch02 ch03; do echo "## $ch"; CH=$ch LOGN=0 TESTS=/dev/stdin bash /projects/sandbox/.tools/t2.sh <<'X' | grep -av "^---"
q /api/employees/zhangsan
X
done
for ch in ch04 ch05 ch06 ch07 ch10; do echo "## $ch 真实服务器"; CH=$ch LOGN=0 TESTS=/dev/stdin bash /projects/sandbox/.tools/t2.sh <<'X' | grep -av "^---"
q /api/dev/token; q "/api/me?code=test"; q /api/auth-url
X
done
for ch in ch05 ch06 ch07 ch10; do echo "## $ch 测试工具"; MOCK=1 CH=$ch LOGN=0 NORELOAD=1 WHO='李四（lisi）,孙七（sunqi）,公司外部人员（不是企业成员）' TESTS=/projects/sandbox/.tools/t06.sh bash /projects/sandbox/.tools/t2.sh | grep -a "^[0-9][0-9][0-9] "; done
echo "## ch05 答案"; MOCK=1 PRE=/projects/sandbox/.tools/pre/6ans.sh CH=ch05 LOGN=0 WHO='张三（zhangsan）' TESTS=/projects/sandbox/.tools/t06.sh bash /projects/sandbox/.tools/t2.sh | grep -a "^[0-9][0-9][0-9] "
echo "## ch06 答案"; MOCK=1 PRE=/projects/sandbox/.tools/pre/7ans.sh CH=ch06 LOGN=0 NORELOAD=1 WHO='李四（lisi）' TESTS=/projects/sandbox/.tools/t06.sh bash /projects/sandbox/.tools/t2.sh | grep -a "^[0-9][0-9][0-9] "
