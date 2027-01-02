-- MySQL8.4新手教程/code/ch47/check.sql
SELECT VERSION() AS version, @@log_error AS log_error;
SHOW GLOBAL STATUS WHERE Variable_name IN
  ('Threads_connected','Threads_running','Max_used_connections','Uptime');
SHOW GLOBAL VARIABLES WHERE Variable_name IN
  ('innodb_buffer_pool_size','max_connections');
SELECT table_schema,
       ROUND(SUM(data_length+index_length)/1024/1024,2) AS total_mb
FROM information_schema.tables
WHERE table_schema NOT IN ('mysql','information_schema','performance_schema','sys')
GROUP BY table_schema ORDER BY total_mb DESC;
SELECT table_schema,table_name,table_rows,
       ROUND((data_length+index_length)/1024/1024,2) AS total_mb
FROM information_schema.tables
WHERE table_schema='shop'
ORDER BY data_length+index_length DESC;
