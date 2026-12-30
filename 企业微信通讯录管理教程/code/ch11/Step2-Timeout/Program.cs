// Ch11Demo\Program.cs（第 2 步：设置超时，并捕获超时异常）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

// 默认超时是 100 秒。这里改成 2 秒，方便演示；正式程序用 30 秒左右
var http = new HttpClient
{
    BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"),
    Timeout = TimeSpan.FromSeconds(2)
};

try
{
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
    string syncToken = (string)syncJson["access_token"]!;

    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"请求失败：{ex.Message}");
}
catch (TaskCanceledException ex)
{
    // 超过 Timeout 还没收到回答，HttpClient 放弃等待，抛的是这个异常
    Console.WriteLine($"请求超时：{ex.Message}");
}
