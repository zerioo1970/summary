# 第 15 章 打包 Spring Boot 3.5（Gradle）

## 这一章解决什么问题

Spring Boot 程序打包成一个可执行 jar，部署时服务器上要有对版本的 Java。思路和上一章的 .NET 一样：在带 JDK 和 Gradle 的镜像里编译，最终镜像只放 JRE（Java 运行环境）和 jar。

但 Java 项目有两个 .NET 例子里没暴露出来的问题：一是 Gradle 下载依赖慢，一个普通项目几十上百个 jar，每次构建都重新下载就要好几分钟；二是项目目录里堆着 IDEA 的 `.idea`、Gradle 的 `.gradle`、旧的 `build` 目录，动辄几百 MB，构建时全部发给 Docker，既慢又可能把旧文件带进镜像。这一章解决这两件事。

## 开始之前

- 上一章你已经会写多阶段 Dockerfile（`FROM ... AS build`、`COPY --from`），知道“先复制项目文件还原依赖、再复制源代码”能利用缓存，也知道要用 `USER` 避免 root。
- **Ubuntu 上不需要安装 JDK 和 Gradle**，编译在容器里完成。
- 本章的项目放在主目录下的 `price-boot` 目录（仓库里是 `code/ch15/price-boot/`），命令都在这里执行：

```bash
mkdir -p ~/price-boot/src/main/java/com/example/price ~/price-boot/src/main/resources
cd ~/price-boot
```

本章有 3 个新概念：**按变化频率安排构建步骤（依赖层缓存）**、**.dockerignore**、**用 RUN 在镜像里建普通用户**。

> 💡 本章输出是实测的：Spring Boot 3.5.16，Gradle 8.14.9，Java 21.0.13.1。
> 构建用的 `gradle:8.14-jdk21` 镜像约 1.25 GB，运行用的 `eclipse-temurin:21-jre` 约 458 MB，都在 Docker Hub 上。Gradle 依赖从 Maven 中央仓库下载，国内慢的话可以换国内的 Maven 镜像仓库（见本章踩坑警告）。

---

## 15.1 准备项目

和上一章一样，一个最小的价格接口。用 IDEA 或 start.spring.io 生成的项目结构也是这样（start.spring.io 现在默认只提供 Spring Boot 4.x，要 3.5 版本就像下面这样直接写 `build.gradle`）。

```bash
nano settings.gradle
```

```groovy
// settings.gradle
rootProject.name = 'price-boot'
```

```bash
nano build.gradle
```

```groovy
// build.gradle：Spring Boot 3.5 + Java 21
plugins {
    id 'java'
    id 'org.springframework.boot' version '3.5.16'
    id 'io.spring.dependency-management' version '1.1.7'
}

group = 'com.example'
version = '1.0.0'

java {
    toolchain {
        languageVersion = JavaLanguageVersion.of(21)
    }
}

repositories {
    mavenCentral()
}

dependencies {
    implementation 'org.springframework.boot:spring-boot-starter-web'
}

// 只生成可执行的 jar（xxx-1.0.0.jar），不生成 -plain.jar，Dockerfile 里复制时不会搞混
tasks.named('jar') {
    enabled = false
}

// 只下载依赖、不编译：Dockerfile 里先单独执行它，让“下载依赖”成为可以缓存的一层
tasks.register('downloadDependencies') {
    def compile = configurations.compileClasspath
    def runtime = configurations.runtimeClasspath
    doLast {
        // 读取 .files 时 Gradle 才会真正下载这些 jar
        compile.files
        runtime.files
    }
}
```

倒数第二段关掉了普通 jar 任务。Spring Boot 的 Gradle 插件默认会生成两个 jar：可执行的 `price-boot-1.0.0.jar` 和不能直接运行的 `price-boot-1.0.0-plain.jar`。关掉后者，`build/libs` 下只有一个 jar，Dockerfile 里用 `*.jar` 复制时不会拿错。

最后一段自己定义了一个任务 `downloadDependencies`：只把编译和运行要用的 jar 下载下来，不编译。15.2 节的 Dockerfile 会先单独执行它，为什么要专门写这个任务，15.2 节的“改坏一处试试”有实测对比。

```bash
nano src/main/resources/application.properties
```

```properties
# src/main/resources/application.properties
spring.application.name=price-boot
server.port=8080
```

```bash
nano src/main/java/com/example/price/PriceApplication.java
```

```java
// src/main/java/com/example/price/PriceApplication.java
package com.example.price;

import java.net.InetAddress;
import java.time.LocalDateTime;
import java.util.List;
import java.util.Map;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

@SpringBootApplication
@RestController
public class PriceApplication {

    record Product(int id, String code, String name, double price) {}

    private final List<Product> products = List.of(
            new Product(1, "P-001", "彩超主机 X5", 680000.00),
            new Product(2, "P-002", "凸阵探头 C5-1", 45000.00),
            new Product(3, "P-003", "耦合剂 250ml", 18.50));

    public static void main(String[] args) {
        SpringApplication.run(PriceApplication.class, args);
    }

    // 健康检查：返回机器名（容器里就是容器 ID）和 Java 版本
    @GetMapping("/api/health")
    public Map<String, String> health() throws Exception {
        return Map.of(
                "status", "ok",
                "machine", InetAddress.getLocalHost().getHostName(),
                "java", System.getProperty("java.version"),
                "time", LocalDateTime.now().withNano(0).toString());
    }

    @GetMapping("/api/products")
    public List<Product> products() {
        return products;
    }
}
```

为了少建文件，Controller 直接写在启动类里。实际项目中你会把它们分开，并加上 MyBatis-Flex 等依赖，Dockerfile 的写法不变。

## 15.2 Dockerfile：依赖单独一层

### 🖼 图解

![构建步骤按变化频率排序：构建脚本、下载依赖很少变；源代码和编译经常变](images/ch15-layer-order.png)

### 💻 动手

```bash
nano Dockerfile
```

```dockerfile
# Dockerfile：多阶段构建 Spring Boot 3.5（Gradle）
# ---------- 第 1 阶段：用带 Gradle 和 JDK 21 的镜像编译 ----------
FROM gradle:8.14-jdk21 AS build
WORKDIR /src

# 先只复制构建脚本，下载依赖（downloadDependencies 是 build.gradle 里自己加的任务）：build.gradle 不变时，这一层用缓存，不再重新下载
COPY settings.gradle build.gradle ./
RUN gradle downloadDependencies --no-daemon -q

# 再复制源代码并打包成可执行 jar
COPY src ./src
RUN gradle bootJar --no-daemon

# ---------- 第 2 阶段：只带 Java 运行环境（JRE）的最终镜像 ----------
FROM eclipse-temurin:21-jre
WORKDIR /app

# 建一个普通用户来运行程序，不用 root
RUN groupadd --system spring && useradd --system --gid spring spring

COPY --from=build /src/build/libs/*.jar app.jar

EXPOSE 8080
USER spring
ENTRYPOINT ["java", "-jar", "app.jar"]
```

| 步骤 | 说明 |
|---|---|
| `FROM gradle:8.14-jdk21 AS build` | Gradle 官方镜像，里面有 Gradle 8.14 和 JDK 21。用它就不需要项目里的 gradlew |
| `COPY settings.gradle build.gradle ./` | 多个源文件时，目标写成目录（以 `/` 结尾，`./` 就是当前目录 `/src/`） |
| `RUN gradle downloadDependencies --no-daemon -q` | 执行 build.gradle 里自己加的任务，把依赖的 jar 全部下载下来。`-q` 只输出错误；`--no-daemon` 不启动后台守护进程（构建完就结束，容器里不需要它） |
| `COPY src ./src` | 只复制源代码目录，不复制项目里的其他东西 |
| `RUN gradle bootJar --no-daemon` | 打成可执行 jar，放在 `build/libs/` |
| `FROM eclipse-temurin:21-jre` | Eclipse Temurin 是常用的 OpenJDK 发行版，`-jre` 版本只有运行环境，没有编译器 |
| `RUN groupadd ... && useradd ...` | eclipse-temurin 镜像没有专门给程序准备的用户（不像 .NET 镜像有 app；它自带的 `ubuntu` 用户也能用，但名字看不出用途），自己建一个叫 spring 的系统用户 |
| `COPY --from=build /src/build/libs/*.jar app.jar` | 把 jar 复制成固定的名字 `app.jar`，这样 ENTRYPOINT 不用跟着版本号改 |
| `USER spring` | 之后以 spring 用户运行 |
| `ENTRYPOINT ["java", "-jar", "app.jar"]` | 启动命令，和你在命令行里 `java -jar` 一样 |

![build 阶段用 gradle 镜像打出 jar，最终阶段只把 jar 复制到 JRE 镜像里](images/ch15-jar-flow.png)

### 第一次构建

```bash
time docker build -t price-boot:1.0 .
```

```text
……
#10 [build 3/6] COPY settings.gradle build.gradle ./
#10 DONE 0.0s

#11 [stage-1 3/4] RUN groupadd --system spring && useradd --system --gid spring spring
#11 DONE 0.7s

#12 [build 4/6] RUN gradle downloadDependencies --no-daemon -q
#12 DONE 14.6s

#13 [build 5/6] COPY src ./src
#13 DONE 0.2s

#14 [build 6/6] RUN gradle bootJar --no-daemon
#14 1.372 To honour the JVM settings for this build a single-use Daemon process will be forked. ……
#14 11.08 > Task :compileJava
#14 11.08 > Task :processResources
#14 11.08 > Task :classes
#14 11.08 > Task :resolveMainClassName
#14 11.78 > Task :bootJar
#14 11.78
#14 11.78 BUILD SUCCESSFUL in 11s
#14 DONE 12.1s

#15 [stage-1 4/4] COPY --from=build /src/build/libs/*.jar app.jar
#15 DONE 0.1s
……
real	0m29.107s
```

（实测时两个基础镜像已经下载好，Maven 中央仓库访问很快，依赖下载只用了 15 秒。国内网络下这一步常常要几分钟。）

`To honour the JVM settings ... a single-use Daemon process will be forked` 是 Gradle 的提示：虽然要求不用守护进程，它还是会临时起一个专用进程来编译，构建结束就停掉，可以忽略。

### 改一行代码再构建

```bash
sed -i 's/"彩超主机 X5"/"彩超主机 X6"/' src/main/java/com/example/price/PriceApplication.java
time docker build -t price-boot:1.1 .
```

关键几行：

```text
#9 [build 3/6] COPY settings.gradle build.gradle ./
#9 CACHED
#10 [build 4/6] RUN gradle downloadDependencies --no-daemon -q
#10 CACHED
#11 [build 5/6] COPY src ./src
#11 DONE 0.1s
#12 [build 6/6] RUN gradle bootJar --no-daemon
#12 12.08 BUILD SUCCESSFUL in 11s
#12 DONE 12.3s
……
real	0m14.293s
```

下载依赖那一步 `CACHED`，只重新编译，29 秒变成了 14 秒。依赖下载越慢，省下的越多。

### 改坏一处试试：用 gradle dependencies 代替自己写的任务

网上很多文章在这一步写的是 `RUN gradle dependencies`。`dependencies` 是 Gradle 自带的“打印依赖树”的任务，看起来也会去下载依赖。实测在这一步之后数一下 Gradle 缓存里有多少个 jar：

| 这一步执行的任务 | 缓存里的 jar | 缓存里的 pom（依赖说明文件） |
|---|---|---|
| `gradle dependencies` | 23 个，都是 Gradle 插件（Spring Boot 插件、依赖管理插件）自己要用的，没有 spring-web、tomcat | 143 个 |
| `gradle downloadDependencies` | 51 个，多出来的 28 个就是程序真正要用的库 | 143 个 |

`dependencies` 只需要知道“依赖了谁”，所以只下载 pom，不下载 jar。用它的话，程序的 jar 要到后面 `gradle bootJar` 那一步才下载，而这一步每次改代码都会重新执行，依赖层就白分了。实测机器访问 Maven 中央仓库很快，两种写法改代码后的构建时间都是 12 秒左右，看不出差别；在下载慢的网络里，用 `dependencies` 每次改代码都要重新下载那 28 个 jar。

### 🔍 看结果

```bash
docker images price-boot
```

```text
IMAGE            ID             DISK USAGE   CONTENT SIZE   EXTRA
price-boot:1.0   d1cc94842528        493MB          135MB
price-boot:1.1   d8b1c0ae6a88        493MB          135MB
```

493 MB，其中 JRE 镜像本身 458 MB，jar 约 21 MB。如果最终阶段用 `gradle:8.14-jdk21`，镜像会在 1.25 GB 以上。

```bash
docker run --rm --entrypoint ls price-boot:1.1 /app
docker run --rm --entrypoint sh price-boot:1.1 -c 'ls /src 2>&1; which javac || echo 没有javac'
```

```text
app.jar
ls: cannot access '/src': No such file or directory
没有javac
```

最终镜像里只有 `app.jar`，没有源代码，也没有 Java 编译器 `javac`（JRE 不带编译器）。

### 运行

```bash
docker run -d --name boot -p 8081:8080 -e TZ=Asia/Shanghai price-boot:1.0
```

Spring Boot 启动要一两秒，然后看日志：

```bash
docker logs boot 2>&1 | grep -E 'Starting PriceApplication|Tomcat started|Started PriceApplication'
```

```text
2026-12-11T17:43:37.368+08:00  INFO 1 --- [price-boot] [           main] com.example.price.PriceApplication       : Starting PriceApplication v1.0.0 using Java 21.0.13.1 with PID 1 (/app/app.jar started by spring in /app)
2026-12-11T17:43:38.405+08:00  INFO 1 --- [price-boot] [           main] o.s.b.w.embedded.tomcat.TomcatWebServer  : Tomcat started on port 8080 (http) with context path '/'
2026-12-11T17:43:38.415+08:00  INFO 1 --- [price-boot] [           main] com.example.price.PriceApplication       : Started PriceApplication in 1.463 seconds (process running for 1.777)
```

日志里能读到：`using Java 21.0.13.1`、`with PID 1`（容器里的主程序是 1 号进程）、`started by spring`（以 spring 用户运行）、`Tomcat started on port 8080`。时间带 `+08:00`，`TZ` 起作用了（temurin 镜像带有时区数据）。

```bash
curl http://localhost:8081/api/health
curl http://localhost:8081/api/products
docker exec boot id
```

```text
{"machine":"5c91ddf46cee","time":"2026-12-11T17:43:44","java":"21.0.13.1","status":"ok"}
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.0},{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.0},{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.5}]
uid=999(spring) gid=999(spring) groups=999(spring)
```

`Map.of` 不保证字段顺序，所以 health 的字段顺序和代码里写的不一样，这是 Java 的行为，不影响使用。

```bash
docker stop boot
docker rm boot
```

`docker stop` 不到 1 秒：Spring Boot 收到退出信号会正常关闭。

### 改坏一处试试：jar 文件名写死

把 `COPY --from=build /src/build/libs/*.jar app.jar` 写成具体文件名 `price-boot.jar`：

```text
#15 ERROR: failed to calculate checksum of ref ...: "/src/build/libs/price-boot.jar": not found
```

实际的文件名是 `price-boot-1.0.0.jar`（项目名 + 版本号）。用 `*.jar` 通配，改版本号时 Dockerfile 不用跟着改；前提是 `build/libs` 里只有一个 jar，这正是 build.gradle 里关掉 `-plain.jar` 的原因。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 把很少变的步骤（复制构建脚本、下载依赖）放在前面，经常变的（复制源代码、编译）放在后面，平时改代码时前面的步骤都用缓存 |
| 业务场景 | 一个引用了 MyBatis-Flex、SQL Server 驱动、几十个依赖的项目，依赖下载要 3 分钟，排好顺序以后，日常改代码重新构建只要编译的那十几秒 |
| 反例：什么时候不该用 | 依赖层缓存会让你“拿不到新版本”：build.gradle 里写的是 `1.+` 这类动态版本时，文件没变就不会重新下载。依赖要写明确的版本号；确实要刷新就 `docker build --no-cache` |

## 15.3 .dockerignore：不该发给 docker build 的文件

### 🖼 图解

![没有 .dockerignore 且 COPY . . 时发送了 250 MB，有 .dockerignore 时只发送 1 KB](images/ch15-dockerignore.png)

项目在 IDEA 里打开、编译过以后，目录里会多出 `build/`、`.gradle/`、`.idea/` 等，加起来常有几百 MB。

很多 Dockerfile（包括第 14 章的 .NET 例子）用的是 `COPY . .`，会把这些东西全部复制进构建阶段。实测模拟一个用过的项目目录：`build/` 191 MB，`.gradle/` 48 MB，把 Dockerfile 里的 `COPY src ./src` 换成 `COPY . .` 构建：

```text
#5 transferring context: 250.06MB 0.7s done
```

250 MB 都发给了 dockerd，在本机上 0.7 秒，如果 Docker 在远程服务器上就是实打实的网络传输。而且这些文件一变（比如在 IDEA 里又编译了一次），`COPY . .` 和它后面的编译步骤就会重新执行。

### 💻 动手

在项目根目录（和 Dockerfile 同一层）建 `.dockerignore`：

```bash
nano .dockerignore
```

```text
# .dockerignore：这些文件和目录不发送给 docker build
build/
.gradle/
.idea/
*.iml
out/
.git/
Dockerfile
.dockerignore
```

写法和 `.gitignore` 类似：一行一个，可以用 `*` 通配，`#` 开头是注释。把 Dockerfile 和 .dockerignore 自己也排除掉，它们改了不用让 `COPY . .` 重新执行（排除了也不影响 docker build 读取 Dockerfile）。

再构建：

```text
#4 [internal] load .dockerignore
#4 transferring context: 227B done
#5 transferring context: 1.06kB 0.0s done
```

`load .dockerignore` 这一步终于读到了内容（227 字节），构建上下文从 250 MB 变成了 1 KB。

### 🔍 看结果：被排除的文件不影响缓存

还是用 `COPY . .` 的写法。新建一个 `README.md`，构建：

```text
#11 [build 5/6] COPY . .
#11 DONE 0.0s
#12 [build 6/6] RUN gradle bootJar --no-daemon
#12 1.130 To honour the JVM settings for this build ……
```

README.md 是新文件，`COPY . .` 和编译都重新执行了。把 `README.md` 加进 `.dockerignore`，再改一下 README.md 的内容，构建：

```text
#12 [build 6/6] RUN gradle bootJar --no-daemon
#12 CACHED
#14 [build 5/6] COPY . .
#14 CACHED
```

两步都是 `CACHED`：Docker 根本看不到 README.md 了，它怎么改都不影响构建。

### 那 COPY src ./src 还需要 .dockerignore 吗

本章的 Dockerfile 用的是 `COPY settings.gradle build.gradle ./` 和 `COPY src ./src`，只复制需要的东西。BuildKit 很聪明，只会传输 COPY 用到的文件，实测没有 .dockerignore 时也只传了 1.06 kB。

但仍然建议每个项目都写 `.dockerignore`：

| 理由 | 说明 |
|---|---|
| 防止以后有人改成 `COPY . .` | 那时 .dockerignore 会兜底 |
| `src` 里也可能混进不该要的东西 | 比如本地的配置文件、测试数据，在 .dockerignore 里写上 `src/main/resources/application-local.properties` 这样的路径 |
| .NET 项目同样需要 | 第 14 章的 `COPY . .` 会把 `bin/`、`obj/` 带进去，下面的练习 1 解决它 |

### 改坏一处试试

**把 `.dockerignore` 起名成 `dockerignore`（少了点）或 `.dockerignore.txt`**：Docker 不认识，构建日志里 `load .dockerignore` 那一步又变成 `transferring context: 2B`（空的），排除规则全部失效。Windows 资源管理器默认隐藏扩展名，在 Windows 上新建这个文件时尤其容易变成 `.dockerignore.txt`。

**把 `src/` 写进了 .dockerignore**：`COPY src ./src` 会报 `"/src": not found`，因为在 Docker 看来 src 目录不存在了。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `.dockerignore` 列出构建上下文里要排除的文件，被排除的文件不会发给 dockerd，COPY 看不到它们，它们的变化也不影响缓存 |
| 业务场景 | 在开发机上直接对着 IDEA 的项目目录构建镜像，排除 `build/`、`.idea/`、`.gradle/` 后，构建快、镜像里也不会混进旧的编译结果 |
| 反例：什么时候不该用 | 不要把构建要用的文件排除掉（比如 `src/`、`build.gradle`、前端项目的 `package-lock.json`），否则 COPY 报 not found 或者构建结果不对 |

## 15.4 和 .NET 镜像的对比

| 项 | .NET（第 14 章） | Spring Boot（本章） |
|---|---|---|
| 编译用的镜像 | `mcr.microsoft.com/dotnet/sdk:10.0`（1.3 GB） | `gradle:8.14-jdk21`（1.25 GB） |
| 运行用的镜像 | `mcr.microsoft.com/dotnet/aspnet:10.0`（348 MB） | `eclipse-temurin:21-jre`（458 MB） |
| 依赖缓存的写法 | `COPY PriceApi.csproj .` + `dotnet restore` | `COPY settings.gradle build.gradle ./` + `gradle downloadDependencies` |
| 编译结果 | 一个目录（dll + 配置文件） | 一个 jar |
| 默认端口 | 8080（镜像的 `ASPNETCORE_HTTP_PORTS`） | 8080（application.properties 的 `server.port`） |
| 普通用户 | 镜像自带 `app`，`USER $APP_UID` | 自己 `useradd` 建一个，`USER spring` |
| 改配置的环境变量 | `ConnectionStrings__Default=...` | `SPRING_DATASOURCE_URL=...`（属性名写成环境变量的规则：全部大写，点换成下划线，去掉 `-`） |

![.NET 和 Spring Boot 的 Dockerfile 套路相同：依赖层、编译层、运行时镜像、普通用户](images/ch15-two-stage.png)

两者的思路完全一样，记住这个套路，其他语言（Node.js、Python、Go）的程序也照样能打包。

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 依赖层缓存 | 做饭前把不常换的调料提前备好放在固定位置，每天只需要买新鲜菜 |
| 构建上下文 | 搬家时交给搬家公司的所有东西 |
| `.dockerignore` | 一张“这些不用搬”的清单：旧报纸、垃圾、临时杂物 |
| JRE 镜像 | 只带播放器、不带剪辑软件的电脑：能放视频，不能剪 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 每改一行代码，构建都要重新下载依赖几分钟 | 先 `COPY . .` 再编译，任何文件变化都让下载依赖的步骤失效 | 先 COPY 构建脚本并执行 `gradle downloadDependencies`，再 COPY src |
| `"/src/build/libs/price-boot.jar": not found` | jar 的实际文件名带版本号 | 用 `*.jar`，并在 build.gradle 里关掉 plain jar |
| 镜像里跑起来的是旧代码 | `COPY . .` 把开发机上旧的 build 目录也复制进去了，或者复制 jar 时通配符匹配到了多个 jar | 写 `.dockerignore` 排除 `build/`；关掉 plain jar |
| `transferring context` 几百 MB，构建开始前要等很久 | 项目目录里的大文件都被发送给 dockerd | 写 `.dockerignore` |
| `.dockerignore` 写了但不起作用 | 文件名不对（`.dockerignore.txt`），或者不在构建上下文的根目录 | 文件名必须是 `.dockerignore`，放在 `docker build` 最后那个目录下 |
| `gradle downloadDependencies` 那一步很慢或超时 | 容器里访问 Maven 中央仓库慢 | 在 build.gradle 的 repositories 里把国内的 Maven 镜像仓库写在 `mavenCentral()` 前面；第 3 章 3.5 节的 `HTTP_PROXY` 环境变量对 Gradle（Java 程序）不起作用，要用代理得在 `gradle.properties` 里写 `systemProp.https.proxyHost` 和 `systemProp.https.proxyPort`（⚠ 未实机验证） |
| 程序以 root 运行 | temurin 镜像默认用户是 root | `RUN useradd` 建用户，`USER` 切换 |

## 🎯 动手练习

**练习 1：给第 14 章的 .NET 项目加 .dockerignore**

在 `~/PriceApi` 里先用一个临时容器编译一次，让目录里生成 `bin/` 和 `obj/`：

```bash
cd ~/PriceApi
docker run --rm -v ./:/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet build
```

然后写一个 `.dockerignore`，让 `docker build` 不再把 `bin/`、`obj/` 发给 dockerd。

验收标准：

- 加 .dockerignore 之前，构建输出里第二个 `transferring context` 是几百 KB；加了之后只有几百字节；
- `docker run --rm --entrypoint ls price-api:1.4 /app` 的结果和第 14 章一样，程序照常运行。

**练习 2：加一个接口，只重新编译**

给 PriceApplication 加一个 `GET /api/version` 接口，返回 `"1.2"`，构建 `price-boot:1.2`。

验收标准：

- 构建输出里 `gradle downloadDependencies` 那一步是 `CACHED`；
- `curl http://localhost:8081/api/version` 输出 `1.2`。

卡住了看文末参考答案。

## 📌 一句话总结

依赖下载单独一层放前面，`.dockerignore` 挡住无关文件，最终镜像只放 JRE 和 jar。

## 下一章

后端都能打包了。第 16 章把 React 前端构建出来的文件交给 nginx 发布，并学会写 nginx 的配置文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路（完整文件见仓库 `code/ch15/answer1/.dockerignore`）：.NET 项目在开发机上编译后会有 `bin/`、`obj/`；第 14 章的 Dockerfile 用了 `COPY . .`，它们会被发送并复制进构建阶段。排除掉即可，容器里的 `dotnet publish` 会自己重新生成。

```bash
cd ~/PriceApi
docker run --rm -v ./:/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet build
du -sh bin obj
docker build -t price-api:1.4 . 2>&1 | grep 'transferring context'
```

```bash
nano .dockerignore
```

```text
# .dockerignore（.NET 项目）
bin/
obj/
.vs/
*.user
Dockerfile
.dockerignore
```

```bash
docker build -t price-api:1.4 . 2>&1 | grep 'transferring context'
docker run --rm --entrypoint ls price-api:1.4 /app
```

实测，加之前（bin 128 KB、obj 268 KB）：

```text
#4 transferring context: 2B done
#5 transferring context: 308.07kB done
```

加之后：

```text
#4 transferring context: 175B done
#5 transferring context: 177B done
PriceApi
PriceApi.deps.json
PriceApi.dll
……
```

第一行是 .dockerignore 本身的大小（加之前不存在，所以是 2B），第二行是构建上下文。这个小项目的 bin、obj 不大，引用了很多 NuGet 包的项目会有几十 MB。

`-v ./:/src -w /src` 把当前目录挂进 SDK 容器并作为工作目录，`dotnet build` 生成的 bin、obj 就落在主机目录里（属于 root，删除时要 `sudo rm -rf bin obj`）。

### 练习 2

思路：只改了 src 下的 Java 文件，构建脚本没变，依赖层用缓存。

在 PriceApplication 里 `products()` 方法后面加：

```java
    @GetMapping("/api/version")
    public String version() {
        return "1.2";
    }
```

```bash
docker build -t price-boot:1.2 . 2>&1 | grep -A1 'gradle downloadDependencies'
docker rm -f boot
docker run -d --name boot -p 8081:8080 price-boot:1.2
sleep 5
curl http://localhost:8081/api/version
```

```text
#10 [build 4/6] RUN gradle downloadDependencies --no-daemon -q
#10 CACHED
1.2
```
