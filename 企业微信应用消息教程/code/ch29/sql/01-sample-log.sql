-- code\ch29\sql\01-sample-log.sql（第 29 章：往 dbo.MessageLog 放一批示例记录）
-- 先执行第 28 章的 01-create-messagelog.sql 建表。
-- 3 月 5 日 9:00 这一分钟给张三发了 35 条（第 1 步那样一口气发），9:10 给张三、李四各发 1 条汇总
SET NOCOUNT ON;
DECLARE @i int = 1;
WHILE @i <= 35
BEGIN
    INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
    VALUES (CONCAT('SAMPLE_', @i), 'zhangsan', 'text', CONCAT(N'订单 DD20260305', FORMAT(@i, '000'), N' 已发货。'),
            DATEADD(MILLISECOND, @i * 30, '2026-03-05 09:00:10'));
    SET @i += 1;
END
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
VALUES ('SAMPLE_36', 'zhangsan|lisi', 'text', N'今天的发货汇总', '2026-03-05 09:10:00');
