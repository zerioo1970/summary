// Ch08Demo\Program.cs（练习 2 参考答案：同一个 chatid 建两次）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string chatId = "proj2027001";

// ② 同样的请求发两次，模拟「程序不小心运行了两遍」
for (int i = 1; i <= 2; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
    {
        name = "2027年彩超新品项目群",
        owner = "zhangsan",
        userlist = new[] { "zhangsan", "lisi", "wangwu" },
        chatid = chatId,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;

    // ③ 86215 单独处理：群已经在了，不算程序出错
    if (errcode == 0)
        Console.WriteLine($"第 {i} 次：建群成功，chatid：{chatId}");
    else if (errcode == 86215)
        Console.WriteLine($"第 {i} 次：群已存在（chatid {chatId}），不再重复建");
    else
        Console.WriteLine($"第 {i} 次：建群失败 {result.ToJsonString()}");
}
