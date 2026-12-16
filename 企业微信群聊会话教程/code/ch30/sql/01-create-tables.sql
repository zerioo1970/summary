-- code/ch30/sql/01-create-tables.sql（第 30 章：三张表）
-- 在 SSMS 里先选中 WeComDemo 库再执行。
-- 通知表和发送记录表会先删掉再建，想从头再来时重新执行本脚本和 02-test-data.sql。
SET NOCOUNT ON;

DROP TABLE IF EXISTS dbo.NoticeSendLog;   -- 先删引用别人的表
DROP TABLE IF EXISTS dbo.Notice;

-- ① 群表：第 9 章已经建过。这里只在不存在时再建一次，方便本章单独运行
IF OBJECT_ID(N'dbo.WeComAppChat') IS NULL
CREATE TABLE dbo.WeComAppChat (
    ChatId     varchar(32)   NOT NULL,                -- appchat/create 返回的 chatid
    ChatName   nvarchar(50)  NOT NULL,
    OwnerId    varchar(64)   NOT NULL,
    Purpose    nvarchar(100) NULL,                    -- 群用途，通知按它找群（结构和第 9 章相同）
    CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(),
    IsActive   bit           NOT NULL DEFAULT 1,      -- 0 表示已停用（第 18 章），不再发消息
    CONSTRAINT PK_WeComAppChat PRIMARY KEY (ChatId)
);

-- ② 通知表：业务系统只往这里 INSERT，不调企业微信接口
CREATE TABLE dbo.Notice (
    NoticeId   int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Purpose    nvarchar(100) NOT NULL,                -- 目标群用途，对应 WeComAppChat.Purpose
    MsgType    varchar(10)   NOT NULL DEFAULT 'text', -- text 或 markdown
    Title      nvarchar(100) NOT NULL,
    Content    nvarchar(1000) NOT NULL,
    Status     varchar(10)   NOT NULL DEFAULT 'pending', -- pending 待发送 / sent 已发送 / failed 放弃
    RetryCount int           NOT NULL DEFAULT 0,      -- 已经失败了几次
    CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(),
    SendTime   datetime2     NULL                     -- 发送成功的时间
);

-- ③ 发送记录表：每发一次写一行，成功失败都写
CREATE TABLE dbo.NoticeSendLog (
    LogId    int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NoticeId int           NOT NULL REFERENCES dbo.Notice(NoticeId),
    ChatId   varchar(32)   NULL,                      -- 没找到群时为 NULL
    ErrCode  int           NOT NULL,                  -- 0 成功；-1 是本程序约定的「没调到接口」
    ErrMsg   nvarchar(500) NULL,
    SendTime datetime2     NOT NULL DEFAULT SYSDATETIME()
);
