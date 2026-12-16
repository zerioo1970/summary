-- code\ch17\sql\04-except-demo.sql（第 17 章：用 SQL 的 EXCEPT 算同样的两个差集，和 C# 的 Except 对照）
-- 群成员名单来自 appchat/get，这里先手工写成一张临时表
CREATE TABLE #GroupMember (UserId varchar(64) NOT NULL);
INSERT INTO #GroupMember VALUES ('zhangsan'), ('lisi'), ('wangwu');

PRINT N'要加的人：名单上有、群里没有';
SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = '2026'
EXCEPT
SELECT UserId FROM #GroupMember;

PRINT N'要移出的人：群里有、名单上没有';
SELECT UserId FROM #GroupMember
EXCEPT
SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = '2026';

DROP TABLE #GroupMember;
