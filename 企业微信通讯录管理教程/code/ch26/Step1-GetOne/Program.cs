// Ch26Demo\Program.cs（第 1 步：读一个部门，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 读部门详情要用自建应用的 Secret，见 26.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② department/get 是 GET 请求，部门 ID 放在网址里，必填
int deptId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={deptId}");

// ③ 先原样打印
Console.WriteLine(json!.ToJsonString());
