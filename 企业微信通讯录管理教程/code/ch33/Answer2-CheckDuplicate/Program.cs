// Ch33Demo\Program.cs（练习 2 参考答案：改名前先查有没有重名、名称是不是没变）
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
string newName = "管理层";

// ② 读出全部标签（第 35 章），在本地先查
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

string? oldName = null;
foreach (var t in list["taglist"]!.AsArray())
{
    int id = (int)t!["tagid"]!;
    string name = (string)t["tagname"]!;
    if (id == tagId) oldName = name;
    else if (name == newName)
    {
        Console.WriteLine($"「{newName}」已经被标签 {id} 用了，换一个名称。没有提交。");
        return;
    }
}
if (oldName == null) { Console.WriteLine($"找不到标签 {tagId}。没有提交。"); return; }
if (oldName == newName) { Console.WriteLine($"标签 {tagId} 本来就叫「{newName}」，不用改。"); return; }

// ③ 查过了再改
var resp = await http.PostAsJsonAsync($"tag/update?access_token={syncToken}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId}：「{oldName}」→「{newName}」");
