-- code\ch31\sql\02-retry-data.sql（第 31 章：测试数据，模拟「前几次运行以后」表里的样子）
-- 先执行第 30 章的 code\ch30\sql\01-create-tables.sql（会清空两张表），再执行本脚本
SET NOCOUNT ON;
DECLARE @t datetime2 = DATEADD(HOUR, -1, SYSDATETIME());   -- 一小时前那次运行

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty, Status, CreateTime) VALUES
(N'销售例会',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。', 'zhangsan|lisi', NULL, 2, @t),  -- 1 上次网络错误
(N'十二月销售数据', N'十二月销售数据已出，请登录 CRM 查看本部门排名。',    NULL,            '2',  2, @t),  -- 2 上次系统繁忙
(N'工位调整',     N'下周一起行政部搬到 5 楼，请提前整理个人物品。',       'sunqi',         NULL, 2, @t),  -- 3 81013
(N'没填接收人',   N'这条通知录入时忘了填接收人。',                       NULL,            NULL, 2, @t),  -- 4 82001
(N'客户回访',     N'本周请完成华东区重点客户回访。',                      NULL,            '3',  2, @t),  -- 5 已重发 3 次
(N'年会报名',     N'年会定于 1 月 18 日举行，请在本周五前报名。',          NULL,            '2',  0, SYSDATETIME());  -- 6 新通知

INSERT INTO dbo.NoticeSendLog (NoticeId, SendTime, ErrCode, ErrMsg) VALUES
(1, @t, -99,   N'网络错误：An error occurred while sending the request.'),
(2, @t, -1,    N'system busy'),
(3, @t, 81013, N'user & party & tag all invalid'),
(4, @t, 82001, N'All touser & toparty & totag invalid'),
(5, DATEADD(MINUTE, -40, @t), -1, N'system busy'),   -- 第 1 次
(5, DATEADD(MINUTE, -30, @t), -1, N'system busy'),   -- 重发第 1 次
(5, DATEADD(MINUTE, -20, @t), -1, N'system busy'),   -- 重发第 2 次
(5, DATEADD(MINUTE, -10, @t), -1, N'system busy');   -- 重发第 3 次，满了
