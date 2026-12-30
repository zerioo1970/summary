// Ch34Demo\Program.cs（第 2 步：删除前先显示标签里有谁，输入 y 才删）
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

// ② 先用 tag/get（第 36 章）读出这个标签：名称、成员账号、部门 ID。tagid 不存在在这里就停下
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var userIds = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var partyIds = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}）");
Console.WriteLine($"  标签里的成员 {userIds.Count} 人：{string.Join("、", userIds)}");
Console.WriteLine($"  标签里的部门 {partyIds.Count} 个：{string.Join("、", partyIds)}");
Console.WriteLine("删除后不能恢复。成员和部门不会被删除，但他们身上不再有这个标签。");

// ③ 只有输入 y（或 Y）才继续；直接回车、输入 n 或别的内容都算取消
Console.Write("确定要删除吗？输入 y 确认：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y")
{
    Console.WriteLine("已取消，没有删除任何标签。");
    return;
}

// ④ 删除，再读一次核对
var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={syncToken}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var check = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={syncToken}&tagid={tagId}");
Console.WriteLine($"删除后再读标签 {tagId}：errcode={check!["errcode"]}");
