-- code/ch30/sql/answer2-send-log.sql（练习 2：昨天和今天的发送记录）
-- 先执行 01-create-tables.sql、02-test-data.sql，再执行本脚本。
SET NOCOUNT ON;
DECLARE @today datetime2 = CAST(CAST(SYSDATETIME() AS date) AS datetime2);   -- 今天 0 点

INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg, SendTime) VALUES
(7, 'notice01', 0,     N'ok',                              DATEADD(hour, -15, @today)),  -- 昨天 9 点，不算
(1, 'notice01', 0,     N'ok',                              DATEADD(minute, 545, @today)), -- 今天 9:05
(2, 'proj2026', 0,     N'ok',                              DATEADD(minute, 545, @today)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 545, @today)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 545, @today)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 550, @today)), -- 9:10 重发
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 550, @today));
