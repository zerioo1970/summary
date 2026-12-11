# 附录 B 故障排查（按报错信息查）

这里收集了全书各章实测遇到的报错。先用第 1 节的五步找到报错信息，再在后面的表里按关键字查（浏览器里按 `Ctrl + F` 搜报错里的几个英文单词）。

## 1. 出了问题先做这五步

| 步骤 | 命令 | 看什么 |
|---|---|---|
| ① 容器在不在、是什么状态 | `docker ps -a`（Compose 用 `docker compose ps -a`） | `Up`、`Exited (1)`、`Restarting`、`(unhealthy)` |
| ② 看日志的最后几十行 | `docker logs --tail 50 容器名`（Compose 用 `docker compose logs --tail 50 服务名`） | 最后几行通常就是报错原因 |
| ③ 看退出码和健康检查 | `docker inspect 容器名 --format '{{.State.ExitCode}} {{json .State.Health}}'` | 退出码不是 0、健康检查每次的输出 |
| ④ 看配置是不是你以为的那样 | `docker inspect 容器名`、`docker compose config` | 端口、卷、环境变量、镜像版本 |
| ⑤ 进容器里试 | `docker exec -it 容器名 bash`（或 `sh`） | 文件在不在、能不能连上别的服务 |

大多数问题在第 ② 步就能找到原因。

![排查五步：看状态、看日志、看退出码和健康检查、核对配置、进容器试](images/ab-five-steps.png)

## 2. 安装、连接 Docker

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `permission denied while trying to connect to the docker API at unix:///var/run/docker.sock` | 当前用户不在 docker 组，或加组后没重新登录 | `sudo usermod -aG docker $USER`，注销重新登录 | 2 |
| `failed to connect to the docker API at unix:///var/run/docker.sock; check if the path is correct and if the daemon is running` | dockerd 没在运行 | `sudo systemctl start docker`，`sudo systemctl status docker` 看原因 | 2 |
| `apt update` 报 `NO_PUBKEY 7EA0A9C3F273FCD8` / `is not signed` | 钥匙文件没下载或路径不对 | 重新下载 `/etc/apt/keyrings/docker.asc` | 2 |
| `Package 'docker-ce' has no installation candidate` | 加完软件源没 `apt update` | `sudo apt update` 后再装 | 2 |
| 用 `usermod -G docker`（漏了 `-a`）后 `sudo` 不能用了 | 附加组被整体替换 | 用别的管理员账号执行 `usermod -aG sudo 用户名` | 2 |
| 改完 daemon.json 后 Docker 起不来 | JSON 格式错（多逗号、中文引号、`max-file` 写成数字） | `sudo dockerd --validate --config-file /etc/docker/daemon.json` 检查 | 3、22 |
| 改了 daemon.json，`docker info` 里没变化 | 没重启 Docker，或文件不在 `/etc/docker/daemon.json` | `sudo systemctl restart docker` | 3 |
| 改了 daemon.json，旧容器不生效 | 日志等配置在创建容器时就定了 | 重建容器 | 22 |

## 3. 下载镜像

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `docker run hello-world` 卡在下载，最后超时 | 访问 Docker Hub 不稳定 | 配镜像加速或代理 | 3 |
| `invalid mirror: no scheme specified` | 加速地址漏了 `https://` | 写完整地址 | 3 |
| 配了加速还是慢，日志里有 `trying next host` | 加速地址连不上，退回了 Docker Hub | 换一个能用的地址 | 3 |
| `proxyconnect tcp: dial tcp 127.0.0.1:7890: connect: connection refused` | 代理程序没运行或地址写错 | 检查代理；不用了就删掉 `proxies` 并重启 | 3 |
| `mcr.microsoft.com/...` 下载很慢 | 微软仓库不走 Docker Hub 加速 | 配 dockerd 代理，或别处 `docker save` 后 `docker load` | 12、14 |
| `pull access denied for ngnix, repository does not exist` | 镜像名拼错，或是私有镜像 | 检查拼写 | 5 |
| `... not found`（如 `nginx:1.99: not found`） | 这个标签不存在 | 去镜像页面查标签列表 | 5 |
| Compose `up` 时出现 `pull access denied for price-api` | 自己构建的镜像名在 Docker Hub 上不存在，Compose 先试下载 | 正常，会接着构建；可加 `pull_policy: build` | 18 |
| 镜像运行时报 `exec format error` | 镜像的 CPU 架构和服务器不同 | 下载对应架构（`--platform`） | 5 |

## 4. 启动容器

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `docker run ubuntu:26.04` 没反应，容器马上退出 | 主程序 bash 没有终端，立刻结束 | 加 `-it` | 4 |
| `Conflict. The container name "/web" is already in use` | 同名容器已存在（可能已停止） | `docker rm web` 或换名字 | 4 |
| `cannot remove container "web": container is running` | 运行中的容器不能直接删 | `docker rm -f web` | 4 |
| `exec: "-e": executable file not found` | 参数写在了镜像名后面 | 所有参数放在镜像名前面 | 9 |
| `invalid reference format` | 值里有空格没加引号，后半截被当成镜像名 | `-e 'NAME=a b'` | 9 |
| `variable 'TAX_RATE ' contains whitespaces` | env 文件里 `=` 两边有空格 | 写成 `TAX_RATE=0.13` | 9 |
| env 文件里的密码登录不上 | 值加了引号，引号成了密码的一部分 | env 文件里不加引号 | 9 |
| 改了环境变量，`docker restart` 后没生效 | 环境变量在创建容器时定了 | 删掉重建 | 9 |
| `sh -c "echo $X"` 输出空 | 双引号让 `$X` 在主机上就被替换了 | 用单引号 | 9 |
| 容器一直 `Restarting (1)` | 程序每次启动都失败，重启策略在反复拉起 | `docker logs` 找原因；排查时 `docker update --restart no` | 21 |
| 服务器重启后容器都是 Exited | 没设重启策略，或 Docker 没开机自启 | `restart: unless-stopped`；`sudo systemctl enable docker` | 21 |

## 5. 端口和网络

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| 浏览器打不开，`docker ps` 的 PORTS 只有 `80/tcp` | 没加 `-p` | 删掉重建，加 `-p 8080:80` | 6 |
| `curl: (56) Recv failure: Connection reset by peer` | `-p` 右边的容器端口写错（.NET 8 以后的镜像是 8080） | 对照日志里 `Now listening on` 的端口 | 6、14 |
| `Bind for :::8080 failed: port is already allocated` | 主机端口已被另一个容器占用 | 换端口或停掉那个容器；失败的容器要先 `docker rm` | 6 |
| `failed to bind host port 0.0.0.0:9000/tcp: address already in use` | 主机端口被 Docker 以外的程序占用 | `sudo ss -ltnp` 查是谁 | 6 |
| 本机能打开，局域网打不开 | 绑定了 `127.0.0.1`，或云服务器安全组没放行 | 需要对外就去掉 `127.0.0.1:` | 6 |
| `ufw deny` 了端口，局域网照样能访问 | Docker 端口走 FORWARD 链，绕过 UFW | 绑定 `127.0.0.1`，或写 DOCKER-USER 规则 | 26 |
| 加了 DOCKER-USER 规则后，容器访问外部同端口的服务超时 | 回程数据包也被规则匹配 | 规则加 `--ctdir ORIGINAL` | 26 |
| `ufw default ...` 报 `UnicodeEncodeError: 'ascii' codec can't encode characters` | `/etc/ufw/after.rules` 里有中文注释 | 注释改成英文 | 26 |
| `wget: bad address 'api'` / 无法解析主机名 | 两个容器不在同一个自定义网络，或对方没运行 | 加 `--network`；`docker ps` 确认对方 Up | 10 |
| `Connection refused`，报错里有对方的 IP | 用了 `-p` 左边的主机端口 | 容器之间用容器端口 | 10 |
| 连接串写 `localhost` 连不上另一个容器 | 容器里的 localhost 是它自己 | 写对方的容器名 / 服务名 | 10 |
| `network price-net has active endpoints` | 网络里还有容器 | 先删除或断开容器 | 10 |

## 6. 数据卷和文件权限

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| 重建容器后数据没了 | 没挂数据卷 | `-v 卷名:数据目录` | 8 |
| `-v price-site:/...` 看到的不是主机目录 | 没写 `./` 或 `/`，被当成了卷名 | 写 `./price-site` 或完整路径 | 8 |
| nginx 403，日志 `directory index ... is forbidden` | 挂进去的主机目录是空的 | 核对路径，目录里要有 index.html | 8 |
| `volume is in use` | 还有容器（包括已停止的）在用 | 先删容器 | 8 |
| `Read-only file system` | 挂载时加了 `:ro` | 程序确实要写就去掉 `:ro` | 8 |
| 容器写出的文件，主机上 Permission denied | 文件属于 root（或容器里的用户） | `sudo chown -R $USER 目录` | 8、16 |
| SQL Server 日志 `/.system could not be created` / `Permission denied` | 主机目录挂给 `/var/opt/mssql`，uid 10001 没权限 | 用数据卷，或 `sudo chown 10001 目录` | 12 |
| `docker volume ls` 里一堆长编号的卷 | 匿名卷 | 给数据目录写卷名；`docker volume prune` 清理 | 8、24 |
| 用卷名 `-v old-data:/data` 却看到空目录，没报错 | 这个卷已被删除，Docker 自动新建了一个空卷 | 从备份恢复 | 24 |

## 7. 进入容器、看日志

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `exec: "bash": executable file not found in $PATH` | 镜像里没有 bash（如 Alpine） | 用 `sh` | 7 |
| `exec: "vim"`（`ps`、`ping`）`: executable file not found` | 镜像里没装 | 用 `docker cp` 拿出来改；进程用 `docker top` | 7 |
| `container ... is not running` | 容器已停止 | `docker start`；起不来看 `docker logs` | 7 |
| `cannot attach stdin to a TTY-enabled container because stdin is not a terminal` | 脚本 / cron 里用了 `-it`（或 Compose 没加 `-T`） | 脚本里去掉 `-it`；`docker compose exec -T` | 7、23 |
| `docker logs web \| grep xxx` 找不到 | 那行在 stderr | `docker logs web 2>&1 \| grep xxx` | 7 |
| `docker exec web cat /var/log/nginx/access.log` 卡住 | 那个文件是指向 `/dev/stdout` 的链接 | 直接用 `docker logs` | 7 |
| `configured logging driver does not support reading` | 日志驱动是 `none` | 改回 json-file 或 local | 22 |
| 删了容器后 `No such container`，日志也没了 | 日志随容器删除 | 删前 `docker logs 容器 > 文件 2>&1` | 7 |

## 8. 构建镜像

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `'docker buildx build' requires 1 argument` | 漏了最后的构建上下文 `.` | `docker build -t 名字:标签 .` | 13 |
| `failed to read dockerfile: open Dockerfile: no such file or directory` | 目录不对，或文件名不是 `Dockerfile` | `cd` 到正确目录；其他文件名用 `-f` | 13 |
| `"/sites": not found`（COPY 的路径） | 源路径在构建上下文里不存在 | `ls` 核对，路径相对于构建上下文 | 13 |
| `"/src/build/libs/price-boot.jar": not found` | jar 文件名带版本号 | 用 `*.jar`，关掉 plain jar | 15 |
| `The application 'priceapi.dll' does not exist` | dll 名大小写不对 | 照 `/app` 里的实际文件名写 | 14 |
| `` `npm ci` can only install packages when your package.json and package-lock.json ... are in sync `` | 改了 package.json 没更新 lock 文件 | 重新 `npm install` 生成 lock 文件 | 16 |
| `transferring context` 几百 MB | node_modules、build 等目录被发给了 dockerd | 写 `.dockerignore` | 15、16 |
| 每改一行代码都重新下载依赖 | 先 `COPY . .` 再还原依赖 | 先只 COPY 依赖清单并还原，再 COPY 代码 | 14、15 |
| 重新构建了，运行的还是旧内容 | 容器还是用旧镜像建的；或 Compose 没 `--build` | 重建容器；`docker compose up -d --build` | 13、18 |
| 镜像 1 GB 以上 | 最终阶段用了 SDK 镜像 | 多阶段构建，最后用运行时镜像 | 14 |

## 9. Docker Compose

![价格系统启动链上每个服务常见的报错](images/ab-compose-chain.png)

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `no configuration file provided: not found` | 不在 compose.yaml 所在目录 | `cd` 过去，或 `-f 路径` | 18 |
| `yaml: line N: did not find expected key` | 缩进不对齐或用了 Tab | 空格缩进；`docker compose config` 检查 | 18 |
| `services.xxx.environment must be a mapping` | environment 两种写法混用 | 统一用 `名字: 值` | 18 |
| `The "SA_PASSWORD" variable is not set` | 没有 `.env`，或不在 compose.yaml 旁边 | 文件名就叫 `.env` | 19 |
| `dependency failed to start: container ...-sqlserver-1 is unhealthy` | 健康检查一直失败（多为密码不对） | `docker inspect 容器 --format '{{json .State.Health}}'` | 19 |
| `dependency failed to start: container ...-sqlserver-1 exited (255)` | 没有 .env，密码为空 | `cp .env.example .env` 并改密码 | 20 |
| `service "db-init" didn't complete successfully: exit 1` | 初始化脚本出错 | `docker compose logs db-init` | 19 |
| db-init `Exited (0)` 但表没建 | sqlcmd 没加 `-b` | 加 `-b` | 19 |
| 健康检查里的密码变量是空的 | 写成了一个 `$`，被 Compose 替换掉 | 写 `$$` | 19 |
| `ACCEPT_EULA` 设了 Y 还说没同意许可 | YAML 把 `Y` 当成 true | 写成 `"Y"` | 19 |
| web 反复 `Exited (1)`，`host not found in upstream` | nginx 比后端先启动，或服务名不一致 | `depends_on`；proxy_pass 用 compose.yaml 里的服务名 | 18、20 |
| `docker compose down -v` 后数据全没了 | `-v` 删除了数据卷 | 只用 `down`；删前先备份 | 19 |

## 10. 数据库

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| MySQL `Database is uninitialized and password option is not specified` | 没设 root 密码 | `-e MYSQL_ROOT_PASSWORD='...'` | 11 |
| MySQL `ERROR 2002 (HY000): Can't connect to local MySQL server through socket` | 还在初始化 | 等日志出现 `ready for connections` | 11 |
| 改了 `MYSQL_ROOT_PASSWORD` 重建后新密码登录不上 | 卷里已有数据，变量不再起作用 | 用旧密码登录后 `ALTER USER` | 11 |
| init 目录里的脚本没执行 | 卷不是空的，或扩展名不对 | 用全新的卷 | 11 |
| MySQL `Cannot downgrade from 90704 to 80413` | 大版本升级后数据文件退不回去 | 用升级前的备份恢复到新卷 | 25 |
| SQL Server `The SQL Server End-User License Agreement (EULA) must be accepted` | 没加 `ACCEPT_EULA=Y` | 加上 | 12 |
| SQL Server `Password validation failed` | sa 密码不够复杂 | 8 位以上，含大写、小写、数字、符号中三类 | 12 |
| sqlcmd `certificate verify failed: self-signed certificate` | 默认验证证书 | `-C`；连接串 `TrustServerCertificate=True` | 12 |
| 中文变成 `??` | 用了 VARCHAR + 默认排序规则 | NVARCHAR + `N'...'`，或 `COLLATE Chinese_PRC_CI_AS` | 12 |
| SSMS 连 `192.168.1.50:1433` 连不上 | SQL Server 用逗号分隔端口 | `192.168.1.50,1433` | 12 |
| `Cannot open backup device ... Operating system error 5(Access is denied.)` | 拷进容器的 .bak 属于 root | `docker compose exec -u root sqlserver chown mssql 文件` | 23 |
| `Exclusive access could not be obtained because the database is in use` | 后端还连着数据库 | 先 `docker compose stop api` | 23 |

## 11. nginx

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| `[emerg] ... in /etc/nginx/conf.d/default.conf:10`，容器退出 | 配置语法错（漏分号、括号不配对） | 按行号检查；先 `nginx -t` | 16 |
| 刷新 `/about` 这类地址 404 | 单页应用没配 `try_files` | `try_files $uri $uri/ /index.html;` | 16 |
| 页面空白，JS 文件 404 | dist 复制到了错误的目录 | `COPY --from=build /src/dist /usr/share/nginx/html` | 16 |
| `host not found in upstream "price-api"` | 后端没启动或不在同一网络 | 先启动后端，加同一个网络 | 17 |
| 502，日志 `connect() failed ... while connecting to upstream` | 后端没运行或端口写错 | `docker ps`；核对容器端口 | 17 |
| 后端重建后 502，upstream 是旧 IP | nginx 只在启动时解析一次名字 | `docker compose restart web`（或 `nginx -s reload`） | 17、25 |
| 所有接口 404，后端看到的路径少了 `/api` | proxy_pass 末尾多了 `/` | `proxy_pass http://price-api:8080;` | 17 |
| 接口返回的是 index.html | `/api/` 的 location 没生效 | 检查 location 拼写 | 17 |
| 浏览器报跨域（CORS） | 前端写了完整的后端地址，绕过了 nginx | 前端只写 `/api/...` | 17 |

## 12. 磁盘、备份、升级

| 报错 / 现象 | 原因 | 怎么改 | 章 |
|---|---|---|---|
| 磁盘快满了，`/var/lib/docker/containers` 很大 | 容器日志不限大小 | max-size / max-file，并重建容器 | 22 |
| 清理后 `up -d` 数据库是空的 | 系统停着时 `docker volume prune -a` 删了数据库卷 | 从备份恢复；永远不用 `-a` | 24 |
| 清理后 `up -d` 开始下载几 GB 镜像 | 系统停着时 `image prune -a` / `system prune -a` | 清理前把要留的系统启动起来 | 24 |
| `conflict: unable to delete price-api:1.0 (must be forced) - container ... is using its referenced image` | 还有容器在用这个镜像 | 先删容器 | 5、24 |
| 删了旧版本镜像，空间几乎没变 | 共用层，只删掉了 UNIQUE SIZE | 看 `docker system df -v` | 24 |
| 恢复后 `up`，Compose 建了个空卷 | 卷名不是 `项目名_卷名` | `docker volume ls` 核对 | 23 |
| 想回退，旧镜像没了 | 新版本用了同一个标签构建 | 每个版本用新标签 | 25 |
| 过一段时间重新部署，行为变了 | 用了 `latest` 或没写标签 | 写明版本号 | 5、25 |

## 13. 还是查不到

1. 把报错里最关键的一句英文（去掉容器 ID、时间、路径这些每次都不一样的部分）放进搜索引擎，后面加上镜像名，比如 `nginx host not found in upstream docker`。
2. 去镜像的官方页面（Docker Hub 上的镜像页、微软的 SQL Server 容器文档）看环境变量和数据目录的说明，大部分启动问题都是变量名或目录写错。
3. 把问题缩小：先不用 Compose，用一条 `docker run` 单独跑那个镜像；能跑通再一项一项加回端口、卷、环境变量，看加到哪一项时出错。
