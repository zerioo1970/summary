// Ch01Demo\Program.cs（练习 2 参考答案：打印全部响应头）
string corpId = "ww1234567890abcdef";   // 假的企业 ID
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";
var resp = await http.GetAsync(url);

Console.WriteLine($"状态码：{(int)resp.StatusCode}");

// 响应头分两处放：resp.Headers 是通用的头，resp.Content.Headers 是描述正文的头（内容类型、长度）
foreach (var h in resp.Headers)
    Console.WriteLine($"{h.Key}: {string.Join(", ", h.Value)}");
foreach (var h in resp.Content.Headers)
    Console.WriteLine($"{h.Key}: {string.Join(", ", h.Value)}");
