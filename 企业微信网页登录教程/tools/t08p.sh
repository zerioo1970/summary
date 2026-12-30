for u in /api/employees/zhangsan /api/dev/token /api/auth-url; do echo "== GET $u"; curl -s -w " → %{http_code}\n" localhost:5080$u; done
cd /projects/sandbox/.tools/pdf && HOME=/projects/sandbox/.tools/home NOSHOT=1 CASES=reload node t08.mjs | head -12
