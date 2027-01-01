#!/bin/bash
# ~/check.sh：第 22 章练习 2，加了限流和维护开关两项
# 用法：bash ~/check.sh            自签证书时，用服务器上的证书文件做验证
#       CA=system bash ~/check.sh  正式证书时，用系统自带的可信证书列表
DOMAIN=www.price.test
IP=127.0.0.1
OPT=(--resolve $DOMAIN:443:$IP --resolve $DOMAIN:80:$IP)
[ "$CA" = system ] || OPT+=(--cacert /etc/ssl/certs/price.test.crt)
pass=0; fail=0
check() {                       # check 说明 实际值 期望值（实际值里包含期望值就算通过）
    if [[ "$2" == *"$3"* ]]; then echo "通过  $1"; pass=$((pass+1)); else echo "失败  $1：期望包含 [$3]，实际是 [$2]"; fail=$((fail+1)); fi
}
h()  { curl -s -D - -o /dev/null "${OPT[@]}" "$@" | tr -d '\r'; }
c()  { curl -s -o /dev/null -w '%{http_code}' "${OPT[@]}" "$@"; }

check "nginx 配置检查"          "$(sudo nginx -t 2>&1)"                                  "test is successful"
check "http 跳转到 https"       "$(h http://$DOMAIN/about?x=1 | grep -i ^location)"      "https://$DOMAIN/about?x=1"
check "首页 200"                "$(c https://$DOMAIN/)"                                  "200"
check "页面路由回退 200"        "$(c https://$DOMAIN/products/2)"                        "200"
check "接口返回 JSON"           "$(curl -s "${OPT[@]}" https://$DOMAIN/api/products/1)"   '"code":"US-100"'
check "程序看到 https"          "$(curl -s "${OPT[@]}" https://$DOMAIN/api/whoami)"       '"scheme":"https"'
check "不存在的静态文件 404"    "$(c https://$DOMAIN/assets/nothing.js)"                 "404"
check "隐藏文件被拒绝"          "$(c https://$DOMAIN/.env)"                              "403"
check "安全响应头"              "$(h https://$DOMAIN/)"                                  "x-frame-options: SAMEORIGIN"
check "assets 也有安全响应头"   "$(h https://$DOMAIN/assets/$(ls /var/www/web/assets | grep '\.js$' | head -1))" "x-frame-options: SAMEORIGIN"
check "index.html 不长期缓存"   "$(h https://$DOMAIN/)"                                  "cache-control: no-cache"
check "JS 启用 gzip"            "$(h -H 'Accept-Encoding: gzip' https://$DOMAIN/assets/$(ls /var/www/web/assets | grep '\.js$' | head -1))" "content-encoding: gzip"
check "Server 头只有 nginx"     "$(h https://$DOMAIN/ | grep -i ^server)|"               "server: nginx|"   # 末尾加 | ：后面再跟 /1.28.3 就对不上
check "版本号确实隐藏"          "$(h https://$DOMAIN/ | grep -i ^server | grep -c '/')"  "0"
check "未知域名被拒绝"          "$(curl -s -o /dev/null -H 'Host: unknown.test' http://$IP/ ; echo "curl退出码=$?")" "curl退出码=52"   # 52：连上了但没有任何回答（444）；nginx 没运行时是 7
check "后端只监听本机"          "$(sudo ss -tlnp | grep ':5080 ')"                      "127.0.0.1:5080"
n429=$(for i in $(seq 40); do c https://$DOMAIN/api/products; echo; done | grep -c 429)
check "接口限流生效"            "$([ "$n429" -gt 0 ] && echo 有429 || echo 没有429)"         "有429"
check "维护开关已关闭"          "$([ -f /var/www/errors/maintenance.on ] && echo 维护中 || echo 已关闭)"  "已关闭"
echo "共 $((pass+fail)) 项：通过 $pass，失败 $fail"
