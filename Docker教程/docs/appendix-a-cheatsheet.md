# 附录 A 常用命令速查表

按用途分类，列出本书用到的命令。每条后面的“章”是详细讲解所在的章节。命令里的 `web`、`price-system` 等名字换成你自己的。

> 💡 普通用户执行 `docker` 不需要 `sudo` 的前提是已经加入 docker 组（第 2 章）。`systemctl`、`du /var/lib/docker`、`ufw`、`iptables` 仍然要 `sudo`。

## 1. Docker 本身

| 做什么 | 命令 | 章 |
|---|---|---|
| 看 Docker 版本 | `docker --version` | 2 |
| 看整体信息（存储、加速地址、代理、日志驱动） | `docker info` | 2、3 |
| 只看加速地址 / 代理 | `docker info \| grep -A2 'Registry Mirrors'`、`docker info \| grep -E 'HTTP Proxy\|HTTPS Proxy'` | 3 |
| 检查 daemon.json 写得对不对 | `sudo dockerd --validate --config-file /etc/docker/daemon.json` | 3 |
| 重启 Docker（改完 daemon.json 后） | `sudo systemctl restart docker` | 3 |
| Docker 开机自启 | `sudo systemctl enable docker` | 21 |
| 当前用户加入 docker 组（之后重新登录） | `sudo usermod -aG docker $USER` | 2 |

## 2. 镜像

| 做什么 | 命令 | 章 |
|---|---|---|
| 下载 | `docker pull nginx:1.30` | 5 |
| 列出 | `docker images`；只看某个名字 `docker images price-api` | 5、24 |
| 删除 | `docker rmi nginx:1.28` | 5 |
| 起别名（打标签） | `docker tag nginx:1.28 my-nginx:stable` | 5 |
| 看镜像详情 | `docker image inspect nginx:1.30` | 5、25 |
| 看镜像的分层历史 | `docker history nginx:1.30` | 5 |
| 导出成文件 / 导入 | `docker save -o nginx.tar nginx:1.30` / `docker load -i nginx.tar` | 5 |
| 构建 | `docker build -t price-site:1.0 .`（最后的点是构建上下文） | 13 |
| 指定 Dockerfile | `docker build -f 文件名 -t 名字:标签 .` | 13 |

## 3. 容器：启动和管理

| 做什么 | 命令 | 章 |
|---|---|---|
| 后台运行，起名字 | `docker run -d --name web nginx:1.30` | 4 |
| 交互运行，退出后自动删除 | `docker run -it --rm ubuntu:26.04 bash` | 4 |
| 端口映射 | `-p 8080:80`；只给本机 `-p 127.0.0.1:8080:80` | 6、26 |
| 挂数据卷 / 主机目录 | `-v mysql-data:/var/lib/mysql` / `-v ./html:/usr/share/nginx/html:ro` | 8 |
| 环境变量 | `-e TZ=Asia/Shanghai`；从文件 `--env-file app.env` | 9 |
| 加入网络 | `--network price-net` | 10 |
| 重启策略 | `--restart unless-stopped` | 21 |
| 日志上限 | `--log-opt max-size=10m --log-opt max-file=3` | 22 |
| 列出运行中 / 全部 | `docker ps` / `docker ps -a` | 4 |
| 停止 / 启动 / 重启 | `docker stop web` / `docker start web` / `docker restart web` | 4 |
| 删除（运行中的加 -f） | `docker rm web` / `docker rm -f web` | 4 |
| 改已有容器的重启策略 | `docker update --restart unless-stopped web` | 21 |
| 看端口映射 | `docker port web` | 6 |
| 看详情（某一项） | `docker inspect web --format '{{.State.Status}}'` | 7 |

## 4. 容器：排查

| 做什么 | 命令 | 章 |
|---|---|---|
| 看日志 | `docker logs web`；最后 20 行 `--tail 20`；持续跟踪 `-f`；带时间 `-t` | 7 |
| 日志里搜索（含错误输出） | `docker logs web 2>&1 \| grep error` | 7 |
| 进入容器 | `docker exec -it web bash`（Alpine 用 `sh`） | 7 |
| 在容器里执行一条命令 | `docker exec web cat /etc/nginx/conf.d/default.conf` | 7 |
| 看容器里的进程 | `docker top web` | 7 |
| 主机和容器之间复制文件 | `docker cp web:/etc/nginx/nginx.conf .` / `docker cp 文件 web:/路径` | 7 |
| 看日志文件位置 | `docker inspect --format '{{.LogPath}}' web` | 22 |

## 5. 数据卷和网络

| 做什么 | 命令 | 章 |
|---|---|---|
| 列出 / 新建 / 删除卷 | `docker volume ls` / `docker volume create 名字` / `docker volume rm 名字` | 8 |
| 看卷在主机上的位置 | `docker volume inspect 名字` | 8 |
| 列出 / 新建 / 删除网络 | `docker network ls` / `docker network create price-net` / `docker network rm price-net` | 10 |
| 把运行中的容器接入网络 | `docker network connect price-net web` | 10 |
| 看网络里有哪些容器 | `docker network inspect price-net` | 10 |

## 6. Docker Compose（在 compose.yaml 所在目录执行）

| 做什么 | 命令 | 章 |
|---|---|---|
| 启动（后台） | `docker compose up -d` | 18 |
| 重新构建后启动 | `docker compose up -d --build` | 18 |
| 只启动 / 更新某个服务 | `docker compose up -d api` | 25 |
| 强制重建容器 | `docker compose up -d --force-recreate` | 22 |
| 停止并删除容器、网络（保留卷） | `docker compose down` | 18 |
| 连数据卷一起删（危险） | `docker compose down -v` | 19 |
| 停止 / 启动 / 重启某个服务 | `docker compose stop api` / `start api` / `restart web` | 18、25 |
| 看状态 | `docker compose ps`；含已退出 `-a` | 18 |
| 看日志 | `docker compose logs api`；跟踪 `-f` | 18 |
| 在服务里执行命令 | `docker compose exec sqlserver bash`；脚本里加 `-T` | 19、23 |
| 检查并展开配置 | `docker compose config` | 18 |
| 构建 / 拉取镜像 | `docker compose build api` / `docker compose pull sqlserver` | 25 |
| 看各服务用的镜像 | `docker compose ps --format 'table {{.Service}}\t{{.Image}}\t{{.Status}}'` | 25 |
| 主机和服务之间复制文件 | `docker compose cp 文件 sqlserver:/路径` | 23 |

## 7. 数据库容器

| 做什么 | 命令 | 章 |
|---|---|---|
| MySQL 执行 SQL | `docker exec mysql84 mysql -uroot -p'密码' -e 'SELECT @@version'` | 11 |
| MySQL 导出 | `docker exec mysql84 mysqldump -uroot -p'密码' --databases 库名 > 文件.sql` | 11、25 |
| MySQL 导入 | `docker exec -i mysql84 mysql -uroot -p'密码' < 文件.sql` | 25 |
| SQL Server 执行 SQL | `docker exec sql2022 /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P '密码' -Q "SELECT @@VERSION"` | 12 |
| SQL Server 备份 | `... -Q "BACKUP DATABASE PriceDemo TO DISK = N'/var/opt/mssql/data/PriceDemo.bak' WITH INIT, COMPRESSION"` | 23 |
| 把数据卷打包成文件 | `docker run --rm -v 卷名:/data:ro -v ~/backup:/backup alpine:3.24 tar czf /backup/文件.tar.gz -C /data .` | 23 |
| 把文件恢复到卷 | `docker run --rm -v 卷名:/data -v ~/backup:/backup:ro alpine:3.24 tar xzf /backup/文件.tar.gz -C /data` | 23 |

## 8. 磁盘清理

| 做什么 | 命令 | 章 |
|---|---|---|
| 看空间用在哪 | `docker system df`；明细 `-v` | 24 |
| 看 Docker 目录大小 | `sudo du -sh /var/lib/docker`；日志 `sudo du -sh /var/lib/docker/containers` | 24 |
| 删停止的容器 | `docker container prune`；只删 24 小时前的 `--filter "until=24h"` | 24 |
| 删没在用的镜像 | `docker image prune -a`（要留的系统必须在运行） | 24 |
| 删构建缓存 | `docker builder prune`；全部 `-a` | 24 |
| 删匿名卷 | `docker volume prune`（**不要加 -a**） | 24 |
| 一次清理 | `docker system prune`（不删卷） | 24 |

## 9. 安全

| 做什么 | 命令 | 章 |
|---|---|---|
| 启用 UFW（先放行 SSH） | `sudo ufw allow 22/tcp && sudo ufw enable` | 26 |
| 看 UFW 状态 | `sudo ufw status verbose` | 26 |
| 看 Docker 的端口转发规则 | `sudo iptables -t nat -L DOCKER -n` | 26 |
| 看 DOCKER-USER 规则 | `sudo iptables -L DOCKER-USER -n -v` | 26 |
| 规则写进 `/etc/ufw/after.rules` 后生效 | `sudo ufw reload` | 26 |

## 10. 常用的 compose.yaml 写法

```yaml
# compose.yaml：常用写法汇总（摘自第 18～25 章）
x-logging: &default-logging          # 第 22 章：日志上限，下面用 *default-logging 引用
  driver: json-file
  options:
    max-size: "10m"
    max-file: "3"

services:
  db:
    image: mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04   # 第 25 章：写明版本
    restart: unless-stopped                                            # 第 21 章
    logging: *default-logging
    environment:
      ACCEPT_EULA: "Y"                                                 # 第 19 章：Y 要加引号
      MSSQL_SA_PASSWORD: ${SA_PASSWORD}                                # 第 19 章：从 .env 读
    volumes:
      - mssql-data:/var/opt/mssql                                      # 第 8、19 章
    ports:
      - "127.0.0.1:1433:1433"                                          # 第 26 章：只给本机
    healthcheck:                                                       # 第 19 章
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"$$MSSQL_SA_PASSWORD\" -Q 'SELECT 1' -b -o /dev/null"]
      interval: 5s
      retries: 20

  api:
    build: ./api                                                       # 第 18 章
    image: price-system-api:1.1                                        # 第 25 章：每个版本一个新标签
    restart: unless-stopped
    depends_on:
      db:
        condition: service_healthy                                     # 第 19 章

volumes:
  mssql-data:
```

完整可运行的版本见 `code/ch25/price-system/compose.yaml`。
