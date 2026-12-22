// Ch17Demo\Program.cs（第 3 步：确认后一次 update 提交；群主被移出时由负责人接任）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单：负责人排第一个（第 1 步）
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}
// 名单为空多半是查错了项目或数据还没录。照着同步会把群里的人全部移出，所以直接停下
if (dbList.Count < 2) { Console.WriteLine($"项目 {projectNo} 的名单只有 {dbList.Count} 人，不同步"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单和群主
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string owner = (string)chat["chat_info"]!["owner"]!;
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ④ 差集（第 2 步）
var toAdd = dbList.Except(groupList).ToList();
var toDel = groupList.Except(dbList).ToList();
if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine("群成员和名单一致，不用同步"); return; }

// ⑤ 群主要被移出时，必须同时指定新群主（第 16 章）。名单第一个人就是负责人
string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

Console.WriteLine($"同步 {chatId}：");
Console.WriteLine($"  加入：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"  移出：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
if (newOwner != null) Console.WriteLine($"  群主：{owner} 要被移出，由 {newOwner} 接任");
Console.Write("确认执行吗？输入 y 执行，其他键取消：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，什么都没改"); return; }

// ⑥ 按条件拼请求体：没有要加的人就不写 add_user_list，不换群主就不写 owner。
//    匿名对象的属性是固定的，做不到「有时有、有时没有」，所以这里用 JsonObject
var body = new JsonObject { ["chatid"] = chatId };
if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
if (newOwner != null) body["owner"] = newOwner;

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ⑦ 再查一次确认（第 13 章的习惯）
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"同步完成：群主 {a["owner"]}，成员 {a["userlist"]!.ToJsonString()}");
