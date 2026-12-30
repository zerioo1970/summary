// Ch11Demo\Program.cs（第 1 步：连不上时捕获 HttpRequestException）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

try
{
    // ① 取 access_token
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
    string syncToken = (string)syncJson["access_token"]!;

    // ② 读一个成员
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
catch (HttpRequestException ex)
{
    // ③ 没收到企业微信的回答：网络不通、域名解析失败、地址写错导致 404 等
    Console.WriteLine($"请求失败：{ex.Message}");
}
