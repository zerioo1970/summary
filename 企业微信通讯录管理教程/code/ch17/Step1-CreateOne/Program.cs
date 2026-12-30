// Ch17Demo\Program.cs（第 1 步：新增一个成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写通讯录只能用「通讯录同步」的 Secret，并且要开启「API 编辑通讯录」

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 请求体：userid、name 必填；mobile 和 email 至少要有一个；department 一定要写
var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2 },     // 销售部。部门 ID 写错不会报错，会新建一个部门（17.6 改坏 3）
    position = "销售员",
    gender = "1",                 // 和 user/get 一样是字符串
    to_invite = false             // 先不发邀请，第 22 章再邀请
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 成功时 errcode 是 0，errmsg 是 "created"
if ((int)result["errcode"]! == 0)
    Console.WriteLine($"已新增成员 {body.userid}（{body.name}）");
