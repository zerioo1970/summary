# 只用于沙箱实测：tools/dbrun.sh 只替换 .cs 里的连接串，appsettings.json 用这个脚本在临时目录里替换（PRE）
s#Server=\.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;#Server=127.0.0.1;Database=WeComDemo;User Id=sa;Password=Sa\#WeCom2026;TrustServerCertificate=True;#g
