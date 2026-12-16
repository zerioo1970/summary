-- code/ch30/sql/02-test-data.sql（第 30 章：测试数据）
-- 先执行 01-create-tables.sql，再执行本脚本。
SET NOCOUNT ON;
-- 群表里可能已经有你前面几章存的群，这里只删除、重建下面 4 个测试用的 chatid，不动别的行。

DELETE FROM dbo.WeComAppChat WHERE ChatId IN ('notice01', 'proj2026', 'proj2025', 'other001');

-- 群：前两个正常；proj2025 已停用；other001 是别的应用建的群，被人误登记进来（发送时 86008）
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, IsActive) VALUES
('notice01', N'销售部通知群',     'wangwu',   N'销售部通知', 1),
('proj2026', N'2026年超声项目群', 'zhangsan', N'超声项目',   1),
('proj2025', N'已停用-2025年项目群', 'zhangsan', N'2025项目', 0),
('other001', N'别的应用建的群',   'sunqi',    N'行政通知',   1);

-- 通知：覆盖 7 种情况
INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content, Status, RetryCount) VALUES
(N'销售部通知', 'text',     N'例会通知',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。', 'pending', 0), -- 1 正常发送
(N'超声项目',   'markdown', N'样机到货',     N'L12-5 探头样机已到货，**请周四前**到库房领取。',       'pending', 0), -- 2 正常发送（markdown）
(N'2025项目',   'text',     N'结项提醒',     N'2025 年项目请在月底前提交结项报告。',                   'pending', 0), -- 3 对应的群已停用
(N'财务部通知', 'text',     N'报销截止',     N'本月报销单 25 日截止。',                               'pending', 0), -- 4 没有这个用途的群
(N'行政通知',   'text',     N'停车位调整',   N'下周一起地下车库 B 区暂停使用。',                       'pending', 0), -- 5 发送失败（86008）
(N'行政通知',   'text',     N'消防演练',     N'周三 10:00 消防演练，听到警报请走楼梯。',               'pending', 2); -- 6 已失败 2 次，再失败就放弃

-- 7 三天前已经发过，不应该再读出来
INSERT INTO dbo.Notice (Purpose, MsgType, Title, Content, Status, RetryCount, SendTime) VALUES
(N'销售部通知', 'text', N'上周的通知', N'这一条已经发过了，不应该再发。', 'sent', 0, DATEADD(day, -3, SYSDATETIME()));
