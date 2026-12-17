-- code\ch29\sql\03-daily-person-times.sql（练习 2：每天用了多少人次）
-- 一条消息发给几个人就算几人次：把 ToUser 拆开数行数
-- 只统计 touser 里写明的账号；按部门、标签、@all 发的，表里没有人数，要另外估算
SELECT CONVERT(date, l.SendTime) AS SendDate,
       COUNT(DISTINCT l.LogId)   AS Sends,
       COUNT(*)                  AS PersonTimes
FROM dbo.MessageLog AS l
CROSS APPLY STRING_SPLIT(l.ToUser, '|') AS u
GROUP BY CONVERT(date, l.SendTime)
ORDER BY SendDate;
