-- code/ch30/sql/answer1-multi-chats.sql（练习 1：三个群的用途都是「全员通知」）
-- 先执行 01-create-tables.sql，再执行本脚本。
SET NOCOUNT ON;
DELETE FROM dbo.WeComAppChat WHERE ChatId IN ('notice01', 'proj2026', 'proj2025', 'other001');

INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, IsActive) VALUES
('notice01', N'销售部通知群',     'wangwu',   N'全员通知', 1),
('proj2026', N'2026年超声项目群', 'zhangsan', N'全员通知', 1),
('proj2025', N'已停用-2025年项目群', 'zhangsan', N'全员通知', 0),   -- 停用的不发
('other001', N'别的应用建的群',   'sunqi',    N'全员通知', 1);   -- 发送时 86008

INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content) VALUES
(N'全员通知', 'text', N'放假通知', N'元旦放假 1 月 1 日至 3 日，4 日正常上班。');
