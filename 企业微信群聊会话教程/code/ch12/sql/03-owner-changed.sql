-- code\ch12\sql\03-owner-changed.sql（第 12 章第 3 步用：再模拟一次「群主在手机上转让了群主」）
-- 库里记的 proj2026 群主是 lisi，企业微信里是 zhangsan
UPDATE dbo.WeComAppChat SET OwnerId = 'lisi' WHERE ChatId = 'proj2026';
