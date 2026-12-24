-- code\ch30\sql\02-test-data.sql（第 30 章：测试数据，每条通知验证一种情况）
-- 先执行 01-create-tables.sql。通知 1 是上周已经发过的，带一条发送记录
SET NOCOUNT ON;

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty, Status, CreateTime) VALUES
(N'上周例会纪要', N'上周例会纪要已上传到共享盘，请查阅。', 'zhangsan', NULL, 1, DATEADD(DAY, -7, SYSDATETIME()));
INSERT INTO dbo.NoticeSendLog (NoticeId, SendTime, ErrCode, ErrMsg, MsgId) VALUES
(1, DATEADD(DAY, -7, SYSDATETIME()), 0, N'ok', 'LAST_WEEK_MSGID_0001');

INSERT INTO dbo.Notice (Title, Content, ToUser, ToParty) VALUES
(N'销售例会',     N'周五 15:00 在 3 楼会议室开销售例会，请带上本月报表。',   'zhangsan|lisi', NULL),  -- 2 发给两个人
(N'十二月销售数据', N'十二月销售数据已出，请登录 CRM 查看本部门排名。',      NULL,            '2'),   -- 3 发给销售部
(N'工位调整',     N'下周一起行政部搬到 5 楼，请提前整理个人物品。',         'sunqi',         NULL),  -- 4 孙七不在可见范围
(N'客户回访',     N'本周请完成华东区重点客户回访，礼品找行政孙七领取。',     'sunqi',         '3'),   -- 5 华东区 + 孙七
(N'没填接收人',   N'这条通知录入时忘了填接收人。',                         NULL,            NULL);  -- 6 两个都为空
