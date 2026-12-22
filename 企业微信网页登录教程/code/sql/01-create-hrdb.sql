-- D:\wecom-login\sql\01-create-hrdb.sql
-- 在 SSMS 里用管理员账号（Windows 身份验证或 sa）执行
-- 作用：建示例库 HRDB、员工表 dbo.Employee，以及网站专用的只读 SQL 登录 hr_reader
-- 已有员工表的话，只执行最后"只读登录"那一段，把表名换成你的

IF DB_ID(N'HRDB') IS NULL
    CREATE DATABASE HRDB;
GO
USE HRDB;
GO

IF OBJECT_ID(N'dbo.Employee', N'U') IS NOT NULL
    DROP TABLE dbo.Employee;
GO
CREATE TABLE dbo.Employee (
    LoginName varchar(64)  NOT NULL PRIMARY KEY,  -- 登录名，必须和企业微信的 userid（成员"账号"）完全一致
    EmpName   nvarchar(50) NOT NULL,              -- 姓名
    Mobile    varchar(20)  NULL                   -- 手机号，允许为空
);
GO
INSERT INTO dbo.Employee (LoginName, EmpName, Mobile) VALUES
    ('zhangsan', N'张三', '13800000001'),
    ('lisi',     N'李四', '13800000002'),
    ('wangwu',   N'王五', NULL);                   -- 故意不填手机号，用来看 null 怎样显示
GO

-- ===== 只读登录：网站只用它连库，只能 SELECT 这一张表 =====
USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Hr#Read2026', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
GRANT SELECT ON dbo.Employee TO hr_reader;
GO
