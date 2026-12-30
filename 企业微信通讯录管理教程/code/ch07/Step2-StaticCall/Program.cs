// Ch07Demo\Program.cs（第 2 步：看清请求体是什么，以及扩展方法其实是静态方法）
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 先自己序列化一次，看看匿名对象变成了什么 JSON。
//    JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，结果和真正发出去的一样
var body = new { mobile = "13800000001" };
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, JsonSerializerOptions.Web)}");

// ② 不用 http.PostAsJsonAsync(…) 的写法，直接调用定义它的静态类。两种写法完全一样
var resp = await HttpClientJsonExtensions.PostAsJsonAsync(http, $"user/getuserid?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
