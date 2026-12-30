// Ch30Demo\Program.cs（练习 2 参考答案：交换销售部和华东区的排序）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 先读出两个部门现在的 order，不要凭记忆写数字
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var orders = list["department_id"]!.AsArray().ToDictionary(d => (int)d!["id"]!, d => (long)d!["order"]!);
Console.WriteLine($"交换前：部门 2 order {orders[2]}，部门 3 order {orders[3]}");

// ② 各改一次，把对方的 order 给自己
foreach (var (id, newOrder) in new[] { (2, orders[3]), (3, orders[2]) })
{
    var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", new { id, order = newOrder });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"部门 {id} 修改失败：{result.ToJsonString()}"); return; }
}

// ③ 再读一次，按 order 从大到小输出根部门的下级
var after = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
var top = after!["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 1)
    .OrderByDescending(d => (long)d!["order"]!)
    .Select(d => $"部门 {d!["id"]}（order {d["order"]}）");
Console.WriteLine($"交换后：{string.Join(" → ", top)}");
