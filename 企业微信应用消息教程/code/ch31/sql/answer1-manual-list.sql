-- code\ch31\sql\answer1-manual-list.sql（练习 1：程序不会再自动重发、要人来处理的通知）
SELECT n.NoticeId, n.Title, s.SendCount, last.ErrCode, last.ErrMsg,
       CASE WHEN last.ErrCode NOT IN (-1, -99, 40014, 42001, 45009) THEN N'错误不能靠重发解决'
            ELSE N'重发次数用完' END AS Reason
FROM dbo.Notice AS n
CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
CROSS APPLY (SELECT TOP 1 l.ErrCode, LEFT(l.ErrMsg, 40) AS ErrMsg FROM dbo.NoticeSendLog AS l
             WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
WHERE n.Status = 2
  AND (last.ErrCode NOT IN (-1, -99, 40014, 42001, 45009) OR s.SendCount > 3)   -- 和第 1 步的条件正好相反
ORDER BY n.NoticeId;
