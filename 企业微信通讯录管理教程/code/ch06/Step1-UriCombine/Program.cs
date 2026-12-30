// Ch06Demo\Program.cs（第 1 步：看 BaseAddress 和相对地址拼出来的完整地址）
// HttpClient 发请求前，用 new Uri(BaseAddress, 相对地址) 拼出完整地址，这里不发请求，只看拼的结果
string[] baseAddresses = { "https://qyapi.weixin.qq.com/cgi-bin/", "https://qyapi.weixin.qq.com/cgi-bin" };
string[] relatives = { "gettoken?corpid=ID", "/gettoken?corpid=ID" };

foreach (var b in baseAddresses)
    foreach (var r in relatives)
        Console.WriteLine($"{b,-38} + {r,-20} = {new Uri(new Uri(b), r)}");
