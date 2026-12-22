-- code/ch31/sql/answer1-yesterday-log.sql（练习 1：昨天的发送记录）
-- 先执行第 30 章的 01-create-tables.sql、02-test-data.sql，再执行本脚本。
SET NOCOUNT ON;
DECLARE @yesterday datetime2 = DATEADD(day, -1, CAST(CAST(SYSDATETIME() AS date) AS datetime2));   -- 昨天 0 点

-- 模拟昨天 9:00、9:05、9:10 运行了 3 次：通知 1、2 成功，通知 3、5 失败 3 次后放弃
INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg, SendTime) VALUES
(1, 'notice01', 0,     N'ok',                              DATEADD(minute, 540, @yesterday)),
(2, 'proj2026', 0,     N'ok',                              DATEADD(minute, 540, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 540, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 540, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 545, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 545, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 550, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 550, @yesterday));

UPDATE dbo.Notice SET Status = 'sent', SendTime = DATEADD(minute, 540, @yesterday) WHERE NoticeId IN (1, 2);
UPDATE dbo.Notice SET Status = 'failed', RetryCount = 3 WHERE NoticeId IN (3, 5);
