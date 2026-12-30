sed -i 's/async (string loginName) =>/async (string name) =>/; s/\.Value = loginName;/.Value = name;/; s/登录名为 {loginName}/登录名为 {name}/' Program.cs
