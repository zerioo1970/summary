echo "== GET /api/dev/token"; curl -s -i localhost:5080/api/dev/token | grep -v -i "^date\|^server\|^transfer" | head -${BODYN:-8}; echo
