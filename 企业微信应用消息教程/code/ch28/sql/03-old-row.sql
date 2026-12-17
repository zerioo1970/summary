-- code\ch28\sql\03-old-row.sql（练习 1：放一条 25 小时以前的记录）
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary, SendTime)
VALUES ('MOCK_MSG_000009_vcT8gGc7dFb4bxT35ONjBDz9', 'zhangsan', 'text', N'昨天的值班安排', DATEADD(HOUR, -25, SYSDATETIME()));
