// Ch18Demo\Program.cs（练习 1：把张三加进部门 3，原来的部门和负责人身份都保留）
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

// ② 先读出现在的三个数组，它们一一对应：第 i 个部门、它的排序值、是不是负责人
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
var departments = user["department"]!.AsArray().Select(x => (int)x!).ToList();
var orders = user["order"]!.AsArray().Select(x => (long)x!).ToList();
var leaders = user["is_leader_in_dept"]!.AsArray().Select(x => (int)x!).ToList();
Console.WriteLine($"修改前：部门=[{string.Join(",", departments)}]  负责人=[{string.Join(",", leaders)}]");

// ③ 三个数组各加一项，保持个数相同
int newDept = 3;
if (departments.Contains(newDept)) { Console.WriteLine($"已经在部门 {newDept} 里了，不用改"); return; }
departments.Add(newDept);
orders.Add(0);
leaders.Add(0);

// ④ 完整的列表一起传回去
var body = new { userid = "zhangsan", department = departments, order = orders, is_leader_in_dept = leaders };
var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
Console.WriteLine($"修改后：部门={after!["department"]!.ToJsonString()}  负责人={after["is_leader_in_dept"]!.ToJsonString()}");
