// Ch38Demo\Program.cs（第 1 步：把王五从「管理层」标签里去掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret（第 37 章 37.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 请求体和第 37 章的 addtagusers 一模一样，只是地址换成 deltagusers
int tagId = 1;
string[] users = { "wangwu" };
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={syncToken}", new { tagid = tagId, userlist = users });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 读标签核对：人和部门都打印出来
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
Console.WriteLine($"标签 {tagId} 现在的成员：{string.Join(", ", tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!))}");
Console.WriteLine($"标签 {tagId} 现在的部门：{string.Join(", ", tag["partylist"]!.AsArray().Select(p => (int)p!))}");

// ④ 第 13 章：确认这个人还在企业里。去掉标签只是解除关系，不动成员本身
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var all = page!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).ToHashSet();
foreach (var u in users)
    Console.WriteLine($"{u}：{(all.Contains(u) ? "还在企业里" : "不在企业里")}");
