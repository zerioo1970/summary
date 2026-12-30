-- code\ch14\sql\03-many-employees.sql（第 14 章：再加 1200 个销售部员工，演示超过 1000 人分批）
-- 账号 e0001 … e1200 只是测试数据，企业微信（模拟接口）里没有这些人
WITH n AS (
    SELECT TOP (1200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.Employee (UserId, EmpName, DeptName, IsActive)
SELECT 'e' + RIGHT('000' + CAST(i AS varchar(4)), 4), N'测试员工' + CAST(i AS nvarchar(4)), N'销售部', 1
FROM n;
