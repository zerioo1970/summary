for u in /api/dev/department/3 /api/dev/department/99 /api/dev/token; do echo "== GET $u"; curl -s -i localhost:5080$u | grep -a -v -i "^date\|^server\|^transfer\|^content-type\|^$"; done
