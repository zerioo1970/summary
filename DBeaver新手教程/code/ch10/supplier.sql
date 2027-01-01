USE shop_demo;

DROP TABLE IF EXISTS supplier;

CREATE TABLE supplier
(
    id           INT UNSIGNED NOT NULL AUTO_INCREMENT,
    supplier_name VARCHAR(100) NOT NULL,
    contact_name  VARCHAR(50)  NULL,
    mobile        VARCHAR(20)  NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_supplier_name (supplier_name)
) ENGINE = InnoDB;

ALTER TABLE supplier
    ADD COLUMN is_active BOOLEAN NOT NULL DEFAULT TRUE,
    ADD INDEX ix_supplier_mobile (mobile);
