// Ch17Demo\Program.cs（练习 1 参考答案：带 --preview 时只列出，不执行）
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

// dotnet run -- --preview：只列出要做的事。没有这个参数才真的执行（不再问 y，定时任务里也能跑）
bool preview = args.Contains("--preview");

// ① 数据库名单（第 3 步）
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

// ④ 差集和新群主（第 3 步）
var toAdd = dbList.Except(groupList).ToList();
var toDel = groupList.Except(dbList).ToList();
if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine("群成员和名单一致，不用同步"); return; }
string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

Console.WriteLine($"{(preview ? "[预览] " : "")}同步 {chatId}：");
Console.WriteLine($"  加入：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"  移出：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
if (newOwner != null) Console.WriteLine($"  群主：{owner} 要被移出，由 {newOwner} 接任");

// ⑤ 预览模式到此为止：上面这几行就是「要做的事」，一次接口都不改
if (preview) { Console.WriteLine("预览模式，没有调用 appchat/update。去掉 --preview 再运行才会执行"); return; }

var body = new JsonObject { ["chatid"] = chatId };
if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
if (newOwner != null) body["owner"] = newOwner;

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); Environment.ExitCode = 1; return; }
Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} 已同步 {chatId}");
