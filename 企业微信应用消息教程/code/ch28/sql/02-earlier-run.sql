-- code\ch28\sql\02-earlier-run.sql（第 28 章 28.5：模拟「上一次运行」留在表里的记录）
-- 只用于在模拟接口上实测：这条 msgid 是上一次运行时模拟接口发的，模拟接口重启后已经不认识它
INSERT INTO dbo.MessageLog (MsgId, ToUser, MsgType, Summary)
VALUES ('MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9', 'zhangsan|lisi', 'text', N'3 月 5 日 9:00 销售例会，请准时参加。');
