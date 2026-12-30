-- code\ch30\sql\01-create-tables.sql（第 30 章：建通知表 dbo.Notice 和发送记录表 dbo.NoticeSendLog）
-- 在 WeComDemo 库里执行。两张表已经存在时先删掉再建，里面的数据会清空（练习时方便从头再来）
IF OBJECT_ID(N'dbo.NoticeSendLog') IS NOT NULL DROP TABLE dbo.NoticeSendLog;   -- 先删引用别人的表
IF OBJECT_ID(N'dbo.Notice') IS NOT NULL DROP TABLE dbo.Notice;
GO

-- 通知表：业务系统往这里 INSERT，发送程序读出 Status = 0 的去发
CREATE TABLE dbo.Notice
(
    NoticeId   int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Notice PRIMARY KEY,
    Title      nvarchar(100)  NOT NULL,
    Content    nvarchar(1000) NOT NULL,
    ToUser     varchar(max)   NULL,          -- 成员账号，多个用 | 分隔，例如 zhangsan|lisi
    ToParty    varchar(500)   NULL,          -- 部门 ID，多个用 | 分隔，例如 2|3
    Status     tinyint        NOT NULL CONSTRAINT DF_Notice_Status DEFAULT 0
                              CONSTRAINT CK_Notice_Status CHECK (Status IN (0, 1, 2, 3)),
                                             -- 0 待发送、1 已发送、2 发送失败、3 已撤回
    CreateTime datetime2      NOT NULL CONSTRAINT DF_Notice_CreateTime DEFAULT SYSDATETIME()
);

-- 发送记录表：每调一次 message/send 写一行，成功失败都写
CREATE TABLE dbo.NoticeSendLog
(
    LogId          int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_NoticeSendLog PRIMARY KEY,
    NoticeId       int           NOT NULL CONSTRAINT FK_NoticeSendLog_Notice REFERENCES dbo.Notice (NoticeId),
    SendTime       datetime2     NOT NULL CONSTRAINT DF_NoticeSendLog_SendTime DEFAULT SYSDATETIME(),
    ErrCode        int           NOT NULL,   -- 接口返回的 errcode；-99 是本程序约定的「没拿到返回」（网络错误、超时）
    ErrMsg         nvarchar(500) NOT NULL,
    MsgId          varchar(128)  NULL,       -- 成功时才有，撤回要用（第 31 章）
    InvalidUser    varchar(max)  NULL,       -- 下面四列：返回里不为空时才写，空的写 NULL
    InvalidParty   varchar(500)  NULL,
    InvalidTag     varchar(500)  NULL,
    UnlicensedUser varchar(max)  NULL
);
CREATE INDEX IX_NoticeSendLog_NoticeId ON dbo.NoticeSendLog (NoticeId);   -- 按通知查记录（第 31 章统计次数）
GO
