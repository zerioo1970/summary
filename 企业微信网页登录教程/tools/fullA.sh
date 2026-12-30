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
