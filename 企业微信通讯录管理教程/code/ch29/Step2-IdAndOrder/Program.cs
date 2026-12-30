// Ch29Demo\Program.cs（第 2 步：在华东区下新建「上海办事处」，自己指定 id 和 order）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② id 自己定（必须大于 1，不能和已有部门重复）；order 比华东区下的「销售部」（99997000）大，就排在它前面
var body = new { name = "上海办事处", parentid = 3, order = 99998000, id = 30 };
var resp = await http.PostAsJsonAsync($"department/create?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 只看华东区（ID 3）和它下面的部门，同级按 order 从大到小排，和后台的显示顺序一致
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}&id=3");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var below = list["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 3)
    .OrderByDescending(d => (long)d!["order"]!);
Console.WriteLine("华东区下面的部门（按 order 从大到小）：");
foreach (var d in below)
    Console.WriteLine($"  部门 {d!["id"]}\torder {d["order"]}");
