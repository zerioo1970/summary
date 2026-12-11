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
        (N'P-003', N'耦合剂 250ml',      18.50),
        (N'P-004', N'线阵探头 L12-3',  52000.00),
        (N'P-005', N'相控阵探头 S5-1', 61000.00);
END
GO
