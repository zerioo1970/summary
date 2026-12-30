// Ch08Demo\Program.cs（第 2 步：修改成员时只提交填了的字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

// 要修改的内容：空字符串、空数组表示「这一项不改」
string userId = "lisi";
string newName = "";
string newPosition = "销售主管";
string newMobile = "";
int[] newDepartments = { 2, 4 };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 组装请求体：userid 必填，其他字段有值才加
var body = new JsonObject { ["userid"] = userId };
if (newName != "") body["name"] = newName;
if (newPosition != "") body["position"] = newPosition;
if (newMobile != "") body["mobile"] = newMobile;

// ③ 数组字段：先建一个 JsonArray，把每个元素加进去，再放进 JsonObject
if (newDepartments.Length > 0)
{
    var departments = new JsonArray();
    foreach (var d in newDepartments)
        departments.Add(d);
    body["department"] = departments;
}

// ④ 发之前先打印请求体，确认要改的就是这几个字段
Console.WriteLine($"请求体：{body.ToJsonString()}");

// ⑤ JsonObject 和匿名对象一样，直接交给 PostAsJsonAsync。字段细节见第 18 章
var resp = await http.PostAsJsonAsync($"user/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

// ⑥ 再读一次，确认改了的字段变了，没传的字段没变
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={userId}");
Console.WriteLine($"修改后：姓名 {(string)user!["name"]!}，职务 {(string)user["position"]!}，手机 {(string)user["mobile"]!}，部门 {user["department"]!.ToJsonString()}");
