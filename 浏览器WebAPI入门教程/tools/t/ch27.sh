H='Content-Type: application/json'
echo '### POST 正常'; curl -s -i -X POST localhost:5080/api/products -H "$H" -d '{"code":"P003","name":"探头 E","category":"探头","price":7200}'; echo
echo '### POST 校验失败'; curl -s -i -X POST localhost:5080/api/products -H "$H" -d '{"code":"","name":"","category":"探头","price":0}'; echo
echo '### POST 不带 Content-Type'; curl -s -i -X POST localhost:5080/api/products -d '{"code":"P003"}' | head -3; echo
echo '### POST JSON 写错'; curl -s -i -X POST localhost:5080/api/products -H "$H" -d "{'code':'P003'}" | head -8; echo
echo '### PUT'; curl -s -i -X PUT localhost:5080/api/products/2 -H "$H" -d '{"code":"H001","name":"主机 B","category":"主机","price":49800}'; echo
echo '### PUT 99'; curl -s -i -X PUT localhost:5080/api/products/99 -H "$H" -d '{"code":"H001","name":"主机 B","category":"主机","price":49800}' | head -1; echo
echo '### DELETE'; curl -s -i -X DELETE localhost:5080/api/products/3; echo
echo '### DELETE again'; curl -s -i -X DELETE localhost:5080/api/products/3 | head -1
