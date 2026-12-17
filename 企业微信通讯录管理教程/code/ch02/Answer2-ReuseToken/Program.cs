// Ch02Demo\Program.cs（练习 2 参考答案：一个 access_token 连用两次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 只换一次 token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 有效期内，同一个 token 可以调用任意多次，不用每次都换
for (int i = 1; i <= 2; i++)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
    Console.WriteLine($"第 {i} 次：errcode = {result!["errcode"]}，部门数 = {result["department_id"]?.AsArray().Count}");
}
