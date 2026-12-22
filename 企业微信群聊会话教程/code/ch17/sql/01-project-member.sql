-- code\ch17\sql\01-project-member.sql（第 17 章：项目成员表和测试数据）
-- 这张表代表「业务系统里准的名单」。实际项目里它通常已经存在，名字和列不一样也没关系，
-- 只要能按项目编号查出成员账号就行。
IF OBJECT_ID(N'dbo.ProjectMember', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectMember
    (
        ProjectNo varchar(20)  NOT NULL,           -- 项目编号；群的 chatid = 'proj' + 项目编号（第 8 章的命名规则）
        UserId    varchar(64)  NOT NULL,           -- 企业微信账号（userid），不是姓名
        UserName  nvarchar(20) NOT NULL,           -- 姓名，只给人看
        IsLeader  bit          NOT NULL DEFAULT 0, -- 项目负责人。原群主被移出时，由他接任群主
        CONSTRAINT PK_ProjectMember PRIMARY KEY (ProjectNo, UserId)   -- 同一个人在同一个项目里只有一行
    );
END

-- 测试数据：2026 项目现在的成员是王五（负责人）、李四、赵六。
-- 模拟接口里 proj2026 群的成员是张三（群主）、李四、王五：张三已经调走，赵六是新来的。
INSERT INTO dbo.ProjectMember (ProjectNo, UserId, UserName, IsLeader) VALUES
('2026', 'wangwu',  N'王五', 1),
('2026', 'lisi',    N'李四', 0),
('2026', 'zhaoliu', N'赵六', 0);
