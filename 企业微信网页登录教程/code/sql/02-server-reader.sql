-- D:\wecom-login\sql\02-server-reader.sql
-- 在服务器的 SSMS 里用管理员账号执行（第 10 章）
-- 作用：给网站建一个只读的 SQL 登录 hr_reader，只能 SELECT dbo.Employee
-- 执行前把下面的密码换成你自己定的强密码，并写进服务器上的 appsettings.Production.json

USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
GRANT SELECT ON dbo.Employee TO hr_reader;
GO

-- 检查：hr_reader 在 HRDB 里有哪些权限（应该只有 dbo.Employee 的 SELECT）
SELECT pr.name AS 用户, pe.permission_name AS 权限, OBJECT_NAME(pe.major_id) AS 对象
FROM sys.database_permissions AS pe
JOIN sys.database_principals AS pr ON pe.grantee_principal_id = pr.principal_id
WHERE pr.name = N'hr_reader';
GO
