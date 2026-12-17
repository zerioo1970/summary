// Ch09Demo\Program.cs（练习 1 参考答案：出错时分行打印错误码、说明和查询链接）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0)
{
    string errmsg = (string)tokenJson["errmsg"]!;
    // errmsg 的第一个逗号前面是错误说明；链接在「more info at 」后面，没有就留空
    string reason = errmsg.Split(',')[0];
    int at = errmsg.IndexOf("more info at ");
    string link = at >= 0 ? errmsg.Substring(at + "more info at ".Length) : "";
    Console.WriteLine($"错误码：{tokenJson["errcode"]}");
    Console.WriteLine($"说明：{reason}");
    Console.WriteLine($"查询：{link}");
    return;
}
Console.WriteLine("取得 access_token，errcode 是 0");
