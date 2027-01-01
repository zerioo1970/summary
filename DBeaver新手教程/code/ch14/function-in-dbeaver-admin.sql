USE shop_demo;

-- 本文件由管理员执行，原因见第 14 章“二进制日志限制”。
DROP FUNCTION IF EXISTS fn_price_level;

-- 在 DBeaver 中从 CREATE 完整选到 END，按 Ctrl+Enter。
-- 不要添加 DELIMITER，也不要在 END 后面添加 $$。
CREATE FUNCTION fn_price_level(p_price DECIMAL(10,2))
RETURNS VARCHAR(10)
DETERMINISTIC
NO SQL
BEGIN
    RETURN CASE
        WHEN p_price >= 100000 THEN '高价'
        WHEN p_price >= 10000  THEN '中价'
        ELSE '低价'
    END;
END
