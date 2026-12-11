-- db/init.sql：建库、建表、插入示例数据（可重复执行）
IF DB_ID(N'PriceDemo') IS NULL
    CREATE DATABASE PriceDemo COLLATE Chinese_PRC_CI_AS;
GO
USE PriceDemo;
GO
IF OBJECT_ID(N'dbo.Products') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id    INT IDENTITY(1,1) PRIMARY KEY,
        Code  NVARCHAR(20)  NOT NULL UNIQUE,
        Name  NVARCHAR(100) NOT NULL,
        Price DECIMAL(10,2) NOT NULL
    );
    INSERT INTO dbo.Products (Code, Name, Price) VALUES
        (N'P-001', N'彩超主机 X5',   680000.00),
        (N'P-002', N'凸阵探头 C5-1',  45000.00),
        (N'P-003', N'耦合剂 250ml',      18.50);
END
GO
-- 给程序用的低权限登录名（可以重复执行）
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'price_app')
    CREATE LOGIN price_app WITH PASSWORD = '$(APP_PASSWORD)';
GO
USE PriceDemo;
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'price_app')
BEGIN
    CREATE USER price_app FOR LOGIN price_app;
    ALTER ROLE db_datareader ADD MEMBER price_app;
    ALTER ROLE db_datawriter ADD MEMBER price_app;
END
GO
