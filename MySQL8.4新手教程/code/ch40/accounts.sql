-- MySQL8.4新手教程/code/ch40/accounts.sql
DROP USER IF EXISTS 'chapter40'@'localhost';
DROP USER IF EXISTS 'chapter40'@'127.0.0.1';
DROP USER IF EXISTS 'temporary40'@'localhost';
CREATE USER 'chapter40'@'localhost' IDENTIFIED BY 'Local#40Pass';
CREATE USER 'chapter40'@'127.0.0.1' IDENTIFIED BY 'Tcp#40Pass';
CREATE USER 'temporary40'@'localhost' IDENTIFIED BY 'Old#40Pass';
SELECT user, host, plugin FROM mysql.user
WHERE user IN ('chapter40','temporary40') ORDER BY user, host;
ALTER USER 'temporary40'@'localhost' IDENTIFIED BY 'New#40Pass';
DROP USER 'temporary40'@'localhost';
