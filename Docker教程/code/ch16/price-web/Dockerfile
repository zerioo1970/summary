# Dockerfile：多阶段构建 React 前端，用 nginx 发布
# ---------- 第 1 阶段：用 Node.js 构建 ----------
FROM node:24 AS build
WORKDIR /src

# 先只复制依赖清单并安装：package*.json 不变时，这一层用缓存
COPY package.json package-lock.json ./
RUN npm ci

# 再复制源代码，构建出 dist 目录
COPY . .
RUN npm run build

# ---------- 第 2 阶段：nginx 发布 dist ----------
FROM nginx:1.30

# 用自己的 nginx 配置替换默认配置
COPY nginx/default.conf /etc/nginx/conf.d/default.conf

# 只拿构建结果，Node.js 和源代码都不进最终镜像
COPY --from=build /src/dist /usr/share/nginx/html

EXPOSE 80
