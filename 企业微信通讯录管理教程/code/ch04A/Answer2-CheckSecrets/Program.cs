// Ch04ADemo\Program.cs（练习 2 参考答案：检查 appSecret 是不是填成了通讯录同步的 Secret）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string appSecret = "自建应用的Secret";       // 要检查的就是这一个

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine("appSecret 换 token 失败：" + appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 用 appToken 读一个人。只读，不改任何数据
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
int code = (int)u!["errcode"]!;

// ② 按错误码给出提示
string hint = code switch
{
    0 => "appSecret 能读成员详情，填对了",
    48009 => "appSecret 填成了通讯录同步的 Secret，换成自建应用的 Secret",
    60111 => "账号 zhangsan 不存在，或者不在自建应用的可见范围里（第 14 章）",
    60020 => "电脑的公网 IP 不在自建应用的企业可信IP里（本章 4A.5）",
    _ => "其他错误：" + u.ToJsonString(),
};
Console.WriteLine($"user/get 返回 {code}：{hint}");
