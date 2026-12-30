// Ch06Demo\Program.cs（第 2 步：GET 读取张三的信息，按字段名取值）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② GET 请求：参数都在网址里。这里只用 user/get 演示怎样取值，字段含义见第 14 章
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// ③ 字符串字段：(string) 转成 C# 的 string
string name = (string)user["name"]!;
string mobile = (string)user["mobile"]!;
Console.WriteLine($"姓名：{name}，手机：{mobile}");

// ④ 数字字段：(int) 转成 C# 的 int
int mainDept = (int)user["main_department"]!;
Console.WriteLine($"主部门：{mainDept}");

// ⑤ 数组字段：AsArray() 以后可以 foreach，也可以用 [0] 按下标取
var departments = user["department"]!.AsArray();
Console.WriteLine($"所在部门有 {departments.Count} 个，第一个是 {(int)departments[0]!}");
foreach (var d in departments)
    Console.WriteLine($"  部门 {(int)d!}");

// ⑥ 返回里没有的字段：得到 null，不报错。转成 string? 才能装得下 null
string? nickname = (string?)user["nickname"];
Console.WriteLine($"nickname 是 null 吗：{nickname == null}");
