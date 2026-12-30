// Ch36Demo\Program.cs（第 2 步：取出标签名、成员、部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 要看到成员姓名，用自建应用的 Secret，见 36.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

int tagId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={appToken}&tagid={tagId}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

Console.WriteLine($"标签：{json["tagname"]}（tagid={tagId}）");

// ① userlist 是对象数组，每一项有 userid 和 name。name 可能不返回（36.2），所以用 ?? 兜底
var users = json["userlist"]!.AsArray();
Console.WriteLine($"直接加进标签的成员 {users.Count} 人：");
foreach (var u in users)
{
    string name = (string?)u!["name"] ?? "（没有返回姓名）";
    Console.WriteLine($"  {u["userid"]}\t{name}");
}

// ② partylist 是部门 ID 的数字数组。tag/get 不会把部门里的人展开到 userlist 里（36.4）
var parties = json["partylist"]!.AsArray();
Console.WriteLine($"加进标签的部门 {parties.Count} 个：{string.Join("、", parties.Select(p => (int)p!))}");
