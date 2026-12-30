// Ch25Demo\Program.cs（练习 2 参考答案：输入部门 ID，数出它下面有几个部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

Console.Write("请输入部门 ID：");
if (!int.TryParse(Console.ReadLine(), out int rootId)) { Console.WriteLine("要输入数字"); return; }

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var depts = list["department_id"]!.AsArray();
// 返回里包含部门自己，下级部门数要减 1
int under = depts.Count - 1;
int direct = depts.Count(d => (int)d!["parentid"]! == rootId);
Console.WriteLine($"部门 {rootId} 下面共有 {under} 个部门，其中直属下级 {direct} 个");
