// Ch30Demo\Program.cs（练习 1 参考答案：一次请求同时改名和移动）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 修改部门用它
string appSecret = "自建应用的Secret";       // 读部门名称用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 根部门下已经有「销售部」，直接移过去会重名（30.8 改坏 2），所以同一次请求里把名称一起改掉
var body = new { id = 4, name = "华东销售部", parentid = 1 };
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ② 用自建应用读名称和上级
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id=4");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }
Console.WriteLine($"部门 4：名称={json["department"]!["name"]}  上级={json["department"]!["parentid"]}");
