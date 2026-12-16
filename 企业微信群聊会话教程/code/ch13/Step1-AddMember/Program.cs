// Ch13Demo\Program.cs（第 1 步：把 zhaoliu 加进 proj2026）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 调 appchat/update：chatid 指定改哪个群，add_user_list 写要加的人。
//    name、owner、del_user_list 都不写，企业微信就不动它们
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = "proj2026",
    add_user_list = new[] { "zhaoliu" },
});
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 返回里只有 errcode 和 errmsg，先原样打印出来看看
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine("已把 zhaoliu 加进 proj2026");
