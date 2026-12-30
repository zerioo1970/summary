-- code\ch30\sql\answer2-last-result.sql（练习 2：每条通知最后一次发送的结果）
SELECT n.NoticeId, n.Title, n.Status, x.ErrCode, x.SendTime
FROM dbo.Notice AS n
OUTER APPLY (SELECT TOP 1 l.ErrCode, l.SendTime
             FROM dbo.NoticeSendLog AS l
             WHERE l.NoticeId = n.NoticeId
             ORDER BY l.LogId DESC) AS x     -- LogId 最大的那条就是最后一次
ORDER BY n.NoticeId;
