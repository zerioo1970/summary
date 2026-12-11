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
