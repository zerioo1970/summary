// Ch20Demo\Program.cs（练习 2：删除前把这个人的信息记到日志文件里）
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

string userId = "lisi";
string logFile = Path.GetFullPath("delete-log.txt");

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={syncToken}&userid={userId}");
Console.WriteLine(result!.ToJsonString());

// ② 删除后企业微信里就查不到了，所以把删除前读到的信息和结果一起追加到日志
string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{userId}\t{user["name"]}\t手机={user["mobile"]}\t部门={user["department"]!.ToJsonString()}\terrcode={result["errcode"]}";
File.AppendAllLines(logFile, new[] { line });
Console.WriteLine($"已记录到 {logFile}");
