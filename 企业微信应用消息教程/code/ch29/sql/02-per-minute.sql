-- code\ch29\sql\02-per-minute.sql（第 29 章：查哪个人在哪一分钟收到的消息超过 30 条）
-- ToUser 里是 | 分隔的账号，用 STRING_SPLIT 拆成一人一行（SQL Server 2016 起支持）
-- 注意：按「自然分钟」统计（9:00:00–9:00:59），企业微信是怎样算 1 分钟的未核实
SELECT u.value                              AS UserId,
       CONVERT(varchar(16), l.SendTime, 120) AS SendMinute,   -- 精确到分钟：2026-03-05 09:00
       COUNT(*)                              AS Messages
FROM dbo.MessageLog AS l
CROSS APPLY STRING_SPLIT(l.ToUser, '|') AS u
GROUP BY u.value, CONVERT(varchar(16), l.SendTime, 120)
HAVING COUNT(*) > 30
ORDER BY SendMinute, UserId;
