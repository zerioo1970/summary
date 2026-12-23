-- D:\wecom-login\sql\02-server-reader.sql
-- 在服务器的 SSMS 里用管理员账号执行（第 9 章步骤 4）
-- 作用：给网站建一个只读的 SQL 登录 hr_reader，只能读 dbo.Employee 的三列
-- 执行前把下面两处密码换成你自己定的强密码（两处要一样），并写进服务器上的 appsettings.Production.json
-- 这个脚本不建表、不删表、不改数据，可以在正在使用的服务器上执行；重复执行也没关系

USE master;
GO
IF SUSER_ID(N'hr_reader') IS NULL
    CREATE LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027', CHECK_POLICY = ON, DEFAULT_DATABASE = HRDB;
ELSE
    -- 以前建过（例如在这台机器上执行过第 2 章的 01 脚本）：把密码改成这里写的，保证和配置文件一致
    ALTER LOGIN hr_reader WITH PASSWORD = N'Srv#Read2027';
GO
USE HRDB;
GO
IF USER_ID(N'hr_reader') IS NULL
    CREATE USER hr_reader FOR LOGIN hr_reader;
GO
-- 只给网站要用的三列。你的员工表里如果还有工资、身份证号这类列，hr_reader 也读不到
GRANT SELECT ON dbo.Employee (LoginName, EmpName, Mobile) TO hr_reader;
GO

-- 检查：hr_reader 在 HRDB 里有哪些权限（应该只有 CONNECT 和三列的 SELECT）
SELECT pr.name AS 用户, pe.permission_name AS 权限, OBJECT_NAME(pe.major_id) AS 对象,
       COL_NAME(pe.major_id, pe.minor_id) AS 列
FROM sys.database_permissions AS pe
JOIN sys.database_principals AS pr ON pe.grantee_principal_id = pr.principal_id
WHERE pr.name = N'hr_reader';
GO
