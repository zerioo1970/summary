#!/bin/bash
set -e
M=/projects/sandbox/.tools/mysql84
RUN=/projects/sandbox/.tools/run
cd /projects/sandbox/summary/CSharp连接MySQL教程
$M/bin/mysql -uroot -pRoot#2026 -S $RUN/mysql.sock invoice_demo < code/ch22/03-test-myisam.sql
