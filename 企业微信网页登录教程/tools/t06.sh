cd /projects/sandbox/.tools/pdf && HOME=/projects/sandbox/.tools/home node t06.mjs
echo "== 没有 code"; curl -s -w " %{http_code}\n" localhost:5080/api/me
