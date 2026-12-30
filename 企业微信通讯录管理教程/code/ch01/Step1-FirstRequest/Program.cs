// Ch01Demo\Program.cs（第 1 步：发一个请求，看企业微信怎么回答）
string corpId = "ww1234567890abcdef";   // 假的企业 ID，第 3 章以后换成你自己的
string syncSecret = "通讯录同步的Secret"; // 假的 Secret，这一章不需要真的

var http = new HttpClient();

// ① 拼出请求地址：? 前面是接口地址，? 后面是查询字符串，参数之间用 & 隔开
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";
Console.WriteLine($"问：GET {url}");

// ② 发出 GET 请求，等服务器回答。回答的正文是一段 JSON 文本，先原样打印
string body = await http.GetStringAsync(url);
Console.WriteLine($"答：{body}");
