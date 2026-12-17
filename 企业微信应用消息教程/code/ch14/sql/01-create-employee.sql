-- code\ch14\sql\01-create-employee.sql（第 14 章：员工表）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.Employee', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Employee
    (
        UserId   varchar(64)   NOT NULL,              -- 企业微信账号（userid 最长 64 个字符，只有字母、数字和少数符号）
        EmpName  nvarchar(50)  NOT NULL,              -- 姓名，有中文，用 nvarchar
        DeptName nvarchar(50)  NOT NULL,              -- 部门名称，按 HR 系统的叫法
        IsActive bit           NOT NULL DEFAULT 1,    -- 1 在职，0 离职
        Remark   nvarchar(200) NULL,                  -- 备注：发送时发现账号无效，写在这里（练习 2）
        CONSTRAINT PK_Employee PRIMARY KEY (UserId)   -- 主键起个名字，报错时一眼看出是哪张表
    );
END
