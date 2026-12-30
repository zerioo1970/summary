// Ch09Demo\Program.cs（第 3 步：地址写错时，HTTP 状态码是多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 故意把 gettoken 写成 gettokn，用 GetAsync 看状态码和返回内容
var resp = await http.GetAsync($"gettokn?corpid={corpId}&corpsecret={syncSecret}");
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP 状态码：{(int)resp.StatusCode} {resp.StatusCode}");
Console.WriteLine($"返回内容有 {text.Length} 个字符");

// ② 同一个错地址换成 GetFromJsonAsync：状态码不是 2xx 时它直接抛异常
var json = await http.GetFromJsonAsync<JsonNode>($"gettokn?corpid={corpId}&corpsecret={syncSecret}");
Console.WriteLine(json!.ToJsonString());
