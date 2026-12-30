// Ch14Demo\Program.cs（第 2 步：按字段名取出常用字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 读取成员要用哪个 Secret，见 14.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "zhangsan";
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }

// ① 普通字符串字段。敏感字段可能整个不返回，(string?) 取到 null，所以用 ?? 给个说明
Console.WriteLine($"账号：{u["userid"]}");
Console.WriteLine($"姓名：{u["name"]}");
Console.WriteLine($"职务：{u["position"]}");
Console.WriteLine($"手机：{(string?)u["mobile"] ?? "（没有返回这个字段）"}");
Console.WriteLine($"邮箱：{(string?)u["email"] ?? "（没有返回这个字段）"}");

// ② gender 是字符串 "0"/"1"/"2"，不是数字
string gender = (string?)u["gender"] ?? "0";
Console.WriteLine($"性别：{gender switch { "1" => "男", "2" => "女", _ => "未定义或读不到" }}");

// ③ status 是数字，只有 1 才是正在正常使用企业微信的人
int status = (int)u["status"]!;
string statusText = status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "文档里没有的值"
};
Console.WriteLine($"状态：{status} {statusText}");

// ④ department 和 is_leader_in_dept 是两个数组，按位置一一对应
var depts = u["department"]!.AsArray();
var leaders = u["is_leader_in_dept"]!.AsArray();
for (int i = 0; i < depts.Count; i++)
{
    string leader = (int)leaders[i]! == 1 ? "，是这个部门的负责人" : "";
    Console.WriteLine($"所在部门：{depts[i]}{leader}");
}
Console.WriteLine($"主部门：{u["main_department"]}");

// ⑤ direct_leader 是账号数组，最多 1 个；没有上级时是空数组
var bosses = u["direct_leader"]!.AsArray();
Console.WriteLine($"直属上级：{(bosses.Count == 0 ? "（未设置）" : bosses[0])}");
