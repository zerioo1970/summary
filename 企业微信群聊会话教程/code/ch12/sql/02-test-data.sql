-- code\ch12\sql\02-test-data.sql（第 12 章：测试数据，先执行第 9 章的 01-create-table.sql）
-- 4 行对应 4 种情况，和模拟接口里已有的群对照：
--   proj2026  正常，群名和企业微信一致
--   notice01  正常，但库里存的是旧群名（有人在手机上把群名改成了「销售部通知群」）
--   other001  群存在，但是别的应用建的，appchat/get 返回 86008
--   proj2099  企业微信里没有这个群（建群失败后手工录错了），appchat/get 返回 86003
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, CreateTime) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'2026年超声项目', '2026-01-05 09:30'),
('notice01', N'销售部群',         'wangwu',   N'销售部日常通知', '2026-02-10 14:00'),
('other001', N'别的应用建的群',   'sunqi',    NULL,              '2026-03-01 10:00'),
('proj2099', N'2099年测试项目群', 'zhangsan', N'录错的测试数据', '2026-04-20 16:45');
