CREATE TABLE dbo.CompanyNews (
    NewsId      INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(40)   NOT NULL,   -- 40 个汉字约 120 字节，不超过 128 字节
    Summary     NVARCHAR(150)  NOT NULL,   -- 150 个汉字约 450 字节，不超过 512 字节
    Url         NVARCHAR(500)  NOT NULL,
    PicUrl      NVARCHAR(500)  NOT NULL,
    PublishTime DATETIME2      NOT NULL DEFAULT SYSDATETIME()
);

INSERT INTO dbo.CompanyNews (Title, Summary, Url, PicUrl, PublishTime) VALUES
(N'超声项目一期顺利验收', N'客户对设备性能和培训服务给予了高度评价。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-14'),
(N'华东区 12 月销售额创新高', N'同比增长 35%，感谢各位同事。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-15'),
(N'2027 年春节放假安排', N'1 月 28 日至 2 月 4 日放假，共 8 天。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-16');
