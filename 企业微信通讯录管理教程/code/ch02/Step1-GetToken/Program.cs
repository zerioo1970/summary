// Ch02Demo\Program.cs（第 1 步：用 corpid + Secret 换 access_token）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID：标识「哪家企业」，可以公开
string syncSecret = "通讯录同步的Secret"; // Secret：相当于密码，只在换 token 时用这一次

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 拿 corpid + Secret 去换 access_token。GetFromJsonAsync 把回答的正文解析成 JSON（第 6 章细讲）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

// ② 换到的 access_token 和它的有效秒数
string syncToken = (string)syncJson["access_token"]!;
int expiresIn = (int)syncJson["expires_in"]!;

Console.WriteLine($"access_token：{syncToken}");
Console.WriteLine($"有效期：{expiresIn} 秒（{expiresIn / 60} 分钟）");
Console.WriteLine($"大约在 {DateTime.Now.AddSeconds(expiresIn):HH:mm:ss} 过期，过期后要重新换");
