-- code/sql/04-create-get-invoice-report.sql
-- 创建带 OUT 参数和两个结果集的报表过程。先执行 01、02、03；本脚本可重复执行。
USE invoice_demo;

DROP PROCEDURE IF EXISTS get_invoice_report;

DELIMITER $$
CREATE PROCEDURE get_invoice_report(
    IN  p_submit_by VARCHAR(30),
    IN  p_apply_status TINYINT,
    IN  p_folder_name VARCHAR(50),
    OUT p_total_count INT,
    OUT p_total_amount DECIMAL(14,2)
)
SQL SECURITY DEFINER
BEGIN
    SELECT COUNT(*), COALESCE(SUM(amount), 0)
      INTO p_total_count, p_total_amount
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name);

    SELECT invoice_id, invoice_no, invoice_date, amount, seller_name,
           folder_name, remark
    FROM input_invoice
    WHERE submit_by = p_submit_by
      AND apply_status = p_apply_status
      AND (p_folder_name IS NULL OR folder_name = p_folder_name)
    ORDER BY invoice_date DESC, invoice_id DESC;

    SELECT p_total_count AS total_count,
           p_total_amount AS total_amount;
END$$
DELIMITER ;

GRANT EXECUTE ON PROCEDURE invoice_demo.get_invoice_report
TO 'app_invoice'@'%';

SHOW CREATE PROCEDURE get_invoice_report;
