// Ch21Demo\Program.cs（第 2 步：名单里混进一个不存在的账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② nobody 不存在，夹在两个真实账号中间；lisi 排在它前面
string[] userIds = { "lisi", "nobody", "sunqi" };
var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = userIds });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 不管成功失败，逐个读一遍，看谁还在
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
    int errcode = (int)u!["errcode"]!;
    Console.WriteLine(errcode == 0 ? $"{userId}：还在（{u["name"]}）" : $"{userId}：不存在，errcode={errcode}");
}
