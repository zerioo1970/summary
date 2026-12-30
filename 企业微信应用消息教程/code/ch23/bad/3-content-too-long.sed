/^int contentBytes = /i\
content += new string('好', 230000);   // 23 万个汉字，约 690000 字节
/if (contentBytes > 666 \* 1024)/d
