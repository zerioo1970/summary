curl -s -w "\n%{http_code}\n" localhost:5080/api/me | head -3
