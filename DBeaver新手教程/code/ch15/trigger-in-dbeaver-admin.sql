USE shop_demo;

-- 本文件由管理员执行，原因见第 15 章“二进制日志限制”。
CREATE TABLE IF NOT EXISTS product_price_log
(
    id          BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    product_id  INT UNSIGNED    NOT NULL,
    old_price   DECIMAL(10,2)   NOT NULL,
    new_price   DECIMAL(10,2)   NOT NULL,
    changed_at  DATETIME        NOT NULL DEFAULT CURRENT_TIMESTAMP,
    changed_by  VARCHAR(288)    NOT NULL,
    PRIMARY KEY (id),
    KEY ix_price_log_product (product_id)
) ENGINE = InnoDB;

DROP TRIGGER IF EXISTS trg_product_price_log;

-- 在 DBeaver 中从 CREATE 完整选到 END，按 Ctrl+Enter。
-- 不要添加 DELIMITER，也不要在 END 后面添加 $$。
CREATE TRIGGER trg_product_price_log
AFTER UPDATE ON product
FOR EACH ROW
BEGIN
    IF NOT (NEW.price <=> OLD.price) THEN
        INSERT INTO product_price_log
            (product_id, old_price, new_price, changed_by)
        VALUES
            (NEW.id, OLD.price, NEW.price, USER());
    END IF;
END
