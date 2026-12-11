# Dockerfile：把 site 目录里的静态页面做成镜像
# 以官方 nginx 镜像为基础，它已经包含了 nginx 和启动方式
FROM nginx:1.30

# 把构建目录里的 site/ 复制到 nginx 的网页目录
COPY site/ /usr/share/nginx/html/

# 说明：容器里的程序用 80 端口（只是说明，不会自动映射）
EXPOSE 80
