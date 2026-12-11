# Dockerfile：多阶段构建 .NET 10 Minimal API
# ---------- 第 1 阶段：在 SDK 镜像里编译 ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先只复制项目文件并还原依赖：项目文件不变时，这一层可以用缓存
COPY PriceApi.csproj .
RUN dotnet restore

# 再复制全部源代码并发布
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

# ---------- 第 2 阶段：只带运行时的最终镜像 ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# 只从第 1 阶段拿编译好的结果，SDK 和源代码都不进最终镜像
COPY --from=build /app .

# aspnet 镜像默认在 8080 端口监听
EXPOSE 8080

# 用镜像里预先建好的普通用户 app（编号存在 APP_UID 变量里）运行，不用 root
USER $APP_UID
ENTRYPOINT ["dotnet", "PriceApi.dll"]
