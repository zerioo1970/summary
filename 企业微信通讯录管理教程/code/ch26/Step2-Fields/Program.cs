// Ch26Demo\Program.cs（第 2 步：取出部门的各个字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 读部门详情要用自建应用的 Secret，见 26.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

int deptId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={deptId}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ① 部门的字段都在 department 对象里，不在最外层
var dept = json["department"]!;

// ② 英文名称没设置时是空字符串；可能读不到这个字段时（26.3），?? 让它也变成空字符串
string nameEn = (string?)dept["name_en"] ?? "";

// ③ 负责人是一个账号数组，可能有几个人，也可能一个都没有
var leaders = dept["department_leader"]!.AsArray().Select(x => (string)x!).ToList();

Console.WriteLine($"部门 ID：{dept["id"]}");
Console.WriteLine($"名称：{dept["name"]}");
Console.WriteLine($"英文名称：{(nameEn == "" ? "（未设置）" : nameEn)}");
Console.WriteLine($"负责人：{(leaders.Count == 0 ? "（未设置）" : string.Join("、", leaders))}");
Console.WriteLine($"上级部门 ID：{dept["parentid"]}");
Console.WriteLine($"排序值：{(long)dept["order"]!}");
