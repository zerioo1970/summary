// Ch18Demo\Program.cs（第 3 步：已激活成员的手机号改不了）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 两个人各换一个新手机号：李四未激活，张三已激活
var changes = new Dictionary<string, string>
{
    ["lisi"] = "13900000002",
    ["zhangsan"] = "13900000001",
};

foreach (var (userId, newMobile) in changes)
{
    var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); continue; }

    var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, mobile = newMobile });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 返回 updated 不代表手机号真的改了，要再读一次核对
    var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    string afterMobile = (string)after!["mobile"]!;
    Console.WriteLine($"{before["name"]}（status={before["status"]}）：{before["mobile"]} → 要改成 {newMobile}，接口返回 {result!["errmsg"]}，实际是 {afterMobile}"
        + (afterMobile == newMobile ? "" : "  ← 没改成"));
}
