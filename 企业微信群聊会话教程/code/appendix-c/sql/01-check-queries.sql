-- code\appendix-c\sql\01-check-queries.sql（附录 C：用 SQL 核对数据库）
-- 在 WeComDemo 库里执行。每一段可以单独选中执行（SSMS 里选中后按 F5）。
SET NOCOUNT ON;

-- ① 程序建过的群（第 9 章的表），在用的排前面
SELECT ChatId, ChatName, OwnerId, Purpose, CreateTime, IsActive
FROM dbo.WeComAppChat
ORDER BY IsActive DESC, CreateTime DESC;

-- ② chatid 里有字母数字以外的字符，或末尾有空格（对应 86001、86003）
--    LEN 不算末尾空格，DATALENGTH 算，两者不相等就是有空格
SELECT ChatId, LEN(ChatId) AS Chars, DATALENGTH(ChatId) AS Bytes
FROM dbo.WeComAppChat
WHERE ChatId LIKE '%[^0-9a-zA-Z]%' OR LEN(ChatId) <> DATALENGTH(ChatId);

-- ③ 同一个用途登记了不止一个启用的群（第 30 章：TOP 1 只会取其中一个）
SELECT Purpose, COUNT(*) AS ActiveChats
FROM dbo.WeComAppChat
WHERE IsActive = 1
GROUP BY Purpose
HAVING COUNT(*) > 1;

-- ④ 通知表各状态有几条（第 30 章：pending 待发送、sent 已发送、failed 放弃）
SELECT Status, COUNT(*) AS Notices
FROM dbo.Notice
GROUP BY Status;

-- ⑤ 没发成功的通知和它们的每一次发送记录
SELECT n.NoticeId, n.Title, n.Status, n.RetryCount, l.ChatId, l.ErrCode, l.ErrMsg, l.SendTime
FROM dbo.Notice AS n
LEFT JOIN dbo.NoticeSendLog AS l ON l.NoticeId = n.NoticeId
WHERE n.Status <> 'sent'
ORDER BY n.NoticeId, l.SendTime;

-- ⑥ 最近 2 天的失败按 ErrCode 汇总，拿 ErrCode 去附录 B 查（-1 是第 30 章自己约定的「没调到接口」）
SELECT ErrCode, COUNT(*) AS Times, MAX(ErrMsg) AS SampleMsg
FROM dbo.NoticeSendLog
WHERE ErrCode <> 0 AND SendTime >= DATEADD(day, -2, SYSDATETIME())
GROUP BY ErrCode
ORDER BY Times DESC;
