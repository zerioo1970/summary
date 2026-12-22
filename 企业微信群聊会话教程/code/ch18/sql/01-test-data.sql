-- code\ch18\sql\01-test-data.sql（第 18 章：测试数据，先执行第 9 章的 01-create-table.sql）
-- 和模拟接口里已有的群对照：proj2026、notice01 是本应用建的，other001 是别的应用建的（操作返回 86008）
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, CreateTime) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'2026年超声项目，已结项', '2025-11-01 09:00'),
('notice01', N'销售部通知群',     'wangwu',   N'销售部日常通知',         '2026-03-01 14:00'),
('other001', N'别的应用建的群',   'sunqi',    N'录错的数据',             '2025-06-01 10:00');
