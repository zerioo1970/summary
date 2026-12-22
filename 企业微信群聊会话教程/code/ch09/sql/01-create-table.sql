-- code\ch09\sql\01-create-table.sql（第 9 章：保存程序建的群）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.WeComAppChat', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WeComAppChat
    (
        ChatId     varchar(32)   NOT NULL,                       -- 群 ID：只有字母数字，最长 32 个字符（第 8 章）
        ChatName   nvarchar(50)  NOT NULL,                       -- 群名：最多 50 个字，有中文，用 nvarchar
        OwnerId    varchar(64)   NOT NULL,                       -- 群主账号（userid 最长 64 个字符）
        Purpose    nvarchar(100) NULL,                           -- 用途说明，例如「2026 年超声项目」，可以不填
        CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(), -- 写库的时间，约等于建群时间
        IsActive   bit           NOT NULL DEFAULT 1,             -- 1 在用，0 停用（第 18 章）
        CONSTRAINT PK_WeComAppChat PRIMARY KEY (ChatId)          -- 主键起个名字，报错时一眼看出是哪张表
    );
END
