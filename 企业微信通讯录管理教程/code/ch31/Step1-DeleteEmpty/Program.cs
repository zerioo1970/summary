// Ch31Demo\Program.cs（第 1 步：删除一个空部门，再用 simplelist 确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 删除部门是写入接口，用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 先建一个空部门来删（第 29 章）。真实企业里换成你要删的部门 ID，删掉这一段
var created = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", new { name = "临时项目组", parentid = 1 });
var createJson = await created.Content.ReadFromJsonAsync<JsonNode>();
if ((int)createJson!["errcode"]! != 0) { Console.WriteLine(createJson.ToJsonString()); return; }
int deptId = (int)createJson["id"]!;
Console.WriteLine($"新建了空部门 {deptId}");

// ③ department/delete 是 GET 请求，部门 ID 放在网址里
var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={syncToken}&id={deptId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ simplelist 里应该找不到它了
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
bool stillThere = list["department_id"]!.AsArray().Any(d => (int)d!["id"]! == deptId);
Console.WriteLine(stillThere ? $"部门 {deptId} 还在" : $"部门 {deptId} 已经不在组织架构里了");
