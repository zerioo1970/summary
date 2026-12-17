// Ch30Demo\Program.cs（读出待发送的通知 → 按人或部门发送 → 写发送记录 → 更新状态）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 读出待发送的通知。先整个读进 DataTable：循环里还要在同一个连接上写记录
var notices = new DataTable();
new SqlDataAdapter("SELECT NoticeId, Title, Content, ToUser, ToParty FROM dbo.Notice WHERE Status = 0 ORDER BY NoticeId", conn)
    .Fill(notices);
Console.WriteLine($"待发送的通知 {notices.Rows.Count} 条");

int okCount = 0, failCount = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    // 列是 NULL 时 DataTable 里是 DBNull.Value，as string 得到 null，再变成空字符串
    string toUser = n["ToUser"] as string ?? "";
    string toParty = n["ToParty"] as string ?? "";

    // ③ 拼请求体：接收人按条件加，空的字段不写进 JSON（所以用 JsonObject，不用匿名对象）
    var body = new JsonObject
    {
        ["msgtype"] = "text",
        ["agentid"] = agentId,
        ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
    };
    if (toUser != "") body["touser"] = toUser;
    if (toParty != "") body["toparty"] = toParty;

    // ④ 发送。网络出错时没有返回，记成 -99（本程序自己约定的，企业微信没有这个错误码）
    int errcode;
    string errmsg;
    JsonNode? result = null;
    try
    {
        var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
        result = await resp.Content.ReadFromJsonAsync<JsonNode>();
        errcode = (int)result!["errcode"]!;
        errmsg = (string)result["errmsg"]!;
    }
    catch (HttpRequestException ex)
    {
        errcode = -99;
        errmsg = "网络错误：" + ex.Message;
    }

    // ⑤ 写发送记录、更新状态：放在一个事务里，要么都写上，要么都不写
    var cmd = new SqlCommand("""
        SET XACT_ABORT ON;
        BEGIN TRAN;
        INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
        VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
        UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
        COMMIT;
        """, conn);
    cmd.Parameters.AddWithValue("@NoticeId", noticeId);
    cmd.Parameters.AddWithValue("@ErrCode", errcode);
    cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
    cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
    cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
    cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
    cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
    cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
    cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);   // 成功 1，失败 2
    cmd.ExecuteNonQuery();

    // ⑥ 输出结果（第 7 章讲过：errcode 是 0 也可能有人没收到）
    if (errcode == 0)
    {
        okCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】成功，msgid：{result!["msgid"]}");
        foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
            if ($"{result[key]}" != "") Console.WriteLine($"      {key}：{result[key]}");
    }
    else
    {
        failCount++;
        Console.WriteLine($"  通知 {noticeId}【{n["Title"]}】失败 {errcode}：{errmsg}");
    }

    await Task.Delay(2000);   // 每条之间等 2 秒：同一个人每分钟最多收 30 条，超出的被丢弃（第 29 章讲过）
}
Console.WriteLine($"本次成功 {okCount} 条，失败 {failCount} 条");

// 返回里的字段：不存在或是空字符串时写 NULL（ADO.NET 参数不认 C# 的 null，要写 DBNull.Value）
static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
