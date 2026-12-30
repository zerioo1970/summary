// Ch18Demo\Program.cs（第 2 步：department 是整体替换）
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

// ② 修改前：张三在部门 1、2，是部门 2 的负责人
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"修改前：部门={before["department"]!.ToJsonString()}  负责人={before["is_leader_in_dept"]!.ToJsonString()}");

// ③ 想「再加一个部门 3」，只传了 [1, 3]
var body = new { userid = "zhangsan", department = new[] { 1, 3 } };
var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ 修改后：部门 2 没了，部门 2 负责人的身份也跟着没了
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
Console.WriteLine($"修改后：部门={after!["department"]!.ToJsonString()}  负责人={after["is_leader_in_dept"]!.ToJsonString()}");
