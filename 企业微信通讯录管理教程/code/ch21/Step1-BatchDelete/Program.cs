// Ch21Demo\Program.cs（第 1 步：一次删除两个人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 要删的账号放进 useridlist 数组，一次最多 200 个。删除不能恢复！
string[] userIds = { "lisi", "sunqi" };
var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = userIds });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 用第 13 章的 user/list_id 看看企业里还剩谁
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var remaining = list!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"还剩 {remaining.Count} 人：{string.Join(", ", remaining)}");
