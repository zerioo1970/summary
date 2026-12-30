-- code\ch28\sql\01-create-messagelog.sql（第 28 章：发送记录，存 msgid 用来撤回）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.MessageLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MessageLog
    (
        LogId    int           IDENTITY(1,1) NOT NULL,           -- 自增编号，撤回时按它找记录
        MsgId    varchar(128)  NOT NULL,                         -- 发送返回的 msgid，撤回只认它
        ToUser   varchar(max)  NOT NULL,                         -- 发给谁（touser 原样，| 分隔）
        MsgType  varchar(32)   NOT NULL,                         -- 消息类型：text、textcard……
        Summary  nvarchar(200) NOT NULL,                         -- 内容摘要，给人看的，方便找到要撤回的那条
        SendTime datetime2     NOT NULL DEFAULT SYSDATETIME(),   -- 写库的时间，约等于发送时间（判断 24 小时用）
        Recalled bit           NOT NULL DEFAULT 0,               -- 1 已撤回
        CONSTRAINT PK_MessageLog PRIMARY KEY (LogId)
    );
END
