-- code\ch14\sql\02-test-data.sql（第 14 章：测试数据，先执行 01-create-employee.sql）
-- 示例企业的 5 个员工（李四的账号故意录成 LiSi），再加 2 个员工，用来演示 14.6 节（数据库和企业微信账号不一致）：
--   LiSi     李四的账号在 HR 系统里录成了大小写混写（企业微信里是 lisi）
--   zhouba   周八上个月离职，企业微信里已经删除，HR 表还没改成离职
--   qianjiu  钱九已离职，HR 表里已经是 IsActive = 0
INSERT INTO dbo.Employee (UserId, EmpName, DeptName, IsActive) VALUES
('zhangsan', N'张三', N'销售部', 1),
('LiSi',     N'李四', N'销售部', 1),
('wangwu',   N'王五', N'华东区', 1),
('zhaoliu',  N'赵六', N'华东区', 1),
('sunqi',    N'孙七', N'行政部', 1),
('zhouba',   N'周八', N'销售部', 1),
('qianjiu',  N'钱九', N'销售部', 0);
