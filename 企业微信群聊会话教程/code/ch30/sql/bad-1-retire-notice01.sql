-- code/ch30/sql/bad-1-retire-notice01.sql（改坏 1：把销售部通知群停用）
SET NOCOUNT ON;
UPDATE dbo.WeComAppChat SET IsActive = 0 WHERE ChatId = 'notice01';
