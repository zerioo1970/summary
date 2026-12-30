// Ch33Demo\Program.cs（第 2 步：改名前先检查长度，改完再读一次核对）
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
string newName = "  华东区重点项目组 ";   // 故意带了前后空格，模拟从文件或键盘读进来的值

// ② 先在本地检查：去掉前后空格，不能为空，不能超过 32 个字。
//    这些错误企业微信也会报（40072），但在本地拦下来，提示更清楚，也少调一次接口
newName = newName.Trim();
if (newName.Length == 0 || newName.Length > 32)
{
    Console.WriteLine($"标签名称要 1 到 32 个字，现在是 {newName.Length} 个字，没有提交。");
    return;
}

// ③ 改名
var resp = await http.PostAsJsonAsync($"tag/update?access_token={syncToken}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId} 已改名为「{newName}」，errmsg={result["errmsg"]}");

// ④ 用 tag/list（第 35 章）读出全部标签，核对名称确实变了
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var t in list["taglist"]!.AsArray())
    Console.WriteLine($"{t!["tagid"]}\t{t["tagname"]}");
