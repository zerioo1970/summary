-- code\ch17\sql\02-bad-userid.sql（第 17 章改坏 1 用：名单里录了一个通讯录里没有的账号）
INSERT INTO dbo.ProjectMember (ProjectNo, UserId, UserName, IsLeader) VALUES ('2026', 'sunqi7', N'孙七', 0);
