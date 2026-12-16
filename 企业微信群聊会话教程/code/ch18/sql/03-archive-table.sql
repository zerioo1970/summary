-- code\ch18\sql\03-archive-table.sql（第 18 章练习 2：停用前把群成员存档）
IF OBJECT_ID(N'dbo.WeComAppChatMemberArchive', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WeComAppChatMemberArchive
    (
        ChatId      varchar(32) NOT NULL,                       -- 哪个群
        UserId      varchar(64) NOT NULL,                       -- 成员账号
        IsOwner     bit         NOT NULL DEFAULT 0,             -- 存档时是不是群主
        ArchiveTime datetime2   NOT NULL DEFAULT SYSDATETIME(), -- 什么时候存的
        CONSTRAINT PK_WeComAppChatMemberArchive PRIMARY KEY (ChatId, UserId)
    );
END
