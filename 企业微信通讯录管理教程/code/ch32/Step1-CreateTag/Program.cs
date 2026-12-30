// Ch32Demo\Program.cs（第 1 步：新建标签「消防安全员」）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 标签归创建它的应用所有，本书统一用通讯录同步的 Secret 建（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 只传标签名。新标签是空的，里面的人用第 37 章的 tag/addtagusers 加
var resp = await http.PostAsJsonAsync($"tag/create?access_token={syncToken}", new { tagname = "消防安全员" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 返回的 tagid 要保存下来，改名、删除、加人都用它
Console.WriteLine($"新标签的 ID：{result["tagid"]}");
