// Ch05Demo\Program.cs（第 1 步：取得 access_token）
using System.Net.Http.Json;      // GetFromJsonAsync 在这个命名空间里（第 7 章讲为什么）
using System.Text.Json.Nodes;    // JsonNode 在这个命名空间里

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 3 章）
string syncSecret = "通讯录同步的Secret"; // 换成「通讯录同步」的 Secret（第 3 章）

// 所有接口的地址都以这一段开头，末尾的 / 不能少（第 6 章讲原因）
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 发 GET 请求，把返回的 JSON 读成 JsonNode（第 6 章细讲）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");

// 第一次调接口，先把返回的原始 JSON 整个打印出来
Console.WriteLine(syncJson!.ToJsonString());

// errcode 不是 0 说明出错了，上一行已经打印出错误内容，直接结束（第 9 章细讲）
if ((int)syncJson["errcode"]! != 0) return;

string syncToken = (string)syncJson["access_token"]!; // 调用凭证，后面每个接口都要带上它
int expiresIn = (int)syncJson["expires_in"]!;        // 有效秒数，正常是 7200

Console.WriteLine($"access_token：{syncToken}");
Console.WriteLine($"有效期：{expiresIn} 秒");
