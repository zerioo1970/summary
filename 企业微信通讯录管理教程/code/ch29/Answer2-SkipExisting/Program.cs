// Ch29Demo\Program.cs（练习 2 参考答案：部门已经存在时跳过，程序可以重复运行）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 要建的部门：（名称，上级 ID）。「华南区」故意写两次，模拟程序运行第二遍；「销售部」在根部门下本来就有
var todo = new[] { ("华南区", 1), ("华南区", 1), ("销售部", 1), ("销售部", 3), ("销售部", 2) };

foreach (var (name, parentId) in todo)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int code = (int)json!["errcode"]!;
    if (code == 0)
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：成功，ID {json["id"]}");
    else if (code == 60008)
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：已存在，跳过");   // 同一上级下重名，当作「已经建过了」
    else
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：失败，errcode={code}");
}
