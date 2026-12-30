// Ch06Demo\Program.cs（练习 1 参考答案：列出张三在每个部门是不是负责人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// 两个数组一一对应：department[i] 是部门号，is_leader_in_dept[i] 是在这个部门是不是负责人
var departments = user["department"]!.AsArray();
var leaders = user["is_leader_in_dept"]!.AsArray();
for (int i = 0; i < departments.Count; i++)
{
    string role = (int)leaders[i]! == 1 ? "是负责人" : "不是负责人";
    Console.WriteLine($"部门 {(int)departments[i]!}：{role}");
}
