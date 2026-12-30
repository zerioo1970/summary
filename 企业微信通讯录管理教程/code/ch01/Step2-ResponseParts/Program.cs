// Ch01Demo\Program.cs（第 2 步：把回答拆开看）
string corpId = "ww1234567890abcdef";   // 假的企业 ID
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";

// ① GetAsync 返回整个回答（HttpResponseMessage），不只是正文
var resp = await http.GetAsync(url);

// ② 状态码：HTTP 这一层有没有送到。注意企业微信报错时这里通常也是 200
Console.WriteLine($"状态码：{(int)resp.StatusCode} {resp.StatusCode}");

// ③ 响应头里的内容类型：告诉你正文是什么格式
Console.WriteLine($"内容类型：{resp.Content.Headers.ContentType}");

// ④ 正文：真正的结果在这里，errcode 是 0 才表示成功
string body = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"正文：{body}");
