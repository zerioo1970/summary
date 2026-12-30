// Ch34Demo\Program.cs（练习 2 参考答案：删除前把标签和成员存到文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

int tagId = 2;

// ② 读出标签
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
string userIds = string.Join(",", tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!));
string partyIds = string.Join(",", tag["partylist"]!.AsArray().Select(p => (int)p!));
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}）  成员={userIds}  部门={partyIds}");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何标签。"); return; }

// ③ 先存备份，再删除。备份写不进去会抛异常，程序停下，标签不会被删
string file = Path.GetFullPath("tag-backup.txt");
File.AppendAllLines(file, [$"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\ttagid={tagId}\ttagname={tag["tagname"]}\tuserlist={userIds}\tpartylist={partyIds}"]);
Console.WriteLine($"已备份到 {file}");

var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={syncToken}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
