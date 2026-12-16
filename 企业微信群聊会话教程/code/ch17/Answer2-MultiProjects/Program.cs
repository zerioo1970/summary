// Ch17Demo\Program.cs（练习 2 参考答案：表里有几个项目，就同步几个群）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 一次把全部项目的名单读出来：项目编号 → 成员列表（负责人排第一个）
var lists = new Dictionary<string, List<string>>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ProjectNo, UserId FROM dbo.ProjectMember ORDER BY ProjectNo, IsLeader DESC, UserId", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        string no = ((string)reader["ProjectNo"]).Trim();
        if (!lists.ContainsKey(no)) lists[no] = new List<string>();
        lists[no].Add(((string)reader["UserId"]).Trim());
    }
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）。只取一次，全部项目共用
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个项目同步。一个项目出问题 continue，不影响下一个（第 12 章）
foreach (var (projectNo, dbList) in lists)
{
    string chatId = "proj" + projectNo;
    if (dbList.Count < 2) { Console.WriteLine($"{chatId}：名单只有 {dbList.Count} 人，跳过"); continue; }

    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    int errcode = (int)chat!["errcode"]!;
    if (errcode == 86003) { Console.WriteLine($"{chatId}：群还没建，跳过（按第 9 章先建群）"); continue; }
    if (errcode != 0) { Console.WriteLine($"{chatId}：查询失败 {errcode}，跳过"); continue; }
    string owner = (string)chat["chat_info"]!["owner"]!;
    var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

    var toAdd = dbList.Except(groupList).ToList();
    var toDel = groupList.Except(dbList).ToList();
    if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine($"{chatId}：已经一致"); continue; }
    string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

    var body = new JsonObject { ["chatid"] = chatId };
    if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
    if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
    if (newOwner != null) body["owner"] = newOwner;

    var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{chatId}：同步失败 {result["errcode"]}"); continue; }
    Console.WriteLine($"{chatId}：加入 {toAdd.Count} 人，移出 {toDel.Count} 人{(newOwner != null ? $"，群主换成 {newOwner}" : "")}");
}
