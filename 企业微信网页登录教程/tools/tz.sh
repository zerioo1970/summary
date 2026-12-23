echo "== GET /api/employees/zhangsan"; curl -s -i localhost:5080/api/employees/zhangsan | grep -v -i "^date\|^server\|^transfer" | head -${BODYN:-12}; echo
