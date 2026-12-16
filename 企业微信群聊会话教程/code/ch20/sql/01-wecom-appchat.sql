-- 第 9 章的群表和本书示例企业的两个群（已经按第 9 章建过表、存过数据的，不用执行）
CREATE TABLE dbo.WeComAppChat (
    ChatId     VARCHAR(32)   NOT NULL PRIMARY KEY,
    ChatName   NVARCHAR(50)  NOT NULL,
    OwnerId    VARCHAR(64)   NOT NULL,
    Purpose    NVARCHAR(100) NULL,
    CreateTime DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    IsActive   BIT           NOT NULL DEFAULT 1
);

INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'超声项目通知'),
('notice01', N'销售部通知群', 'wangwu', N'销售部日常通知');
