-- code\appendix-c\sql\02-bad-chatid.sql（附录 C：两行有问题的 chatid，用来验证 01 里的查询 ②）
-- 先执行第 30 章的 01-create-tables.sql、02-test-data.sql。练习完删掉这两行。
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES
('proj-2027', N'横线写进了 chatid', 'zhangsan', N'测试横线'),
('proj2027 ', N'末尾多了一个空格', 'zhangsan', N'测试空格');
