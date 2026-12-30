// Ch01Demo\Program.cs（练习 1 参考答案：查询字符串里少一个参数）
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();

// 故意不写 corpid 参数，只留 corpsecret
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpsecret={syncSecret}";
Console.WriteLine($"问：GET {url}");

string body = await http.GetStringAsync(url);
Console.WriteLine($"答：{body}");
