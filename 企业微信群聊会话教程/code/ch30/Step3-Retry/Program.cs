// Ch30Demo\Program.cs（第 3 步：失败的下次重发，最多 3 次；网络中断和 45009 时停下，剩下的下次再发）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
int maxRetry = 3;                         // 一条通知最多失败 3 次，第 3 次失败后不再重发

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 读出待发通知。失败了但还没到上限的通知，状态仍是 pending，所以这里会再次读出来
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Console.WriteLine($"待发通知 {notices.Rows.Count} 条");

int ok = 0, fail = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    // ③ 找群：只找 IsActive = 1 的，停用的群不发（第 18 章）
    var find = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
    find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = find.ExecuteScalar() as string;

    int errcode;
    string errmsg;
    bool stop = false;                    // true：后面的通知这次都不发了
    if (chatId == null)
    {
        errcode = -1;
        errmsg = $"没有可用的群（用途：{n["Purpose"]}）";
    }
    else
    {
        string content = msgType == "markdown"
            ? $"## {n["Title"]}\n{n["Content"]}"
            : $"【{n["Title"]}】\n{n["Content"]}";
        var body = new JsonObject
        {
            ["chatid"] = chatId,
            ["msgtype"] = msgType,
            [msgType] = new JsonObject { ["content"] = content },
        };
        try
        {
            var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
            var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            // 网络中断、连不上服务器：没拿到返回，记成失败，下次重发。
            // 网络断了，后面的通知也发不出去，不要让它们白白用掉重试次数
            errcode = -1;
            errmsg = "网络错误：" + ex.Message;
            stop = true;
        }
        if (errcode == 45009) stop = true;   // 这一分钟的额度用完了，后面的也会失败（第 29 章）
    }

    // ④ 写发送记录（第 2 步）
    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();

    // ⑤ 改状态：成功 → sent；失败 → 失败次数加 1，到上限才改成 failed，否则保持 pending 等下次
    var update = new SqlCommand(errcode == 0
        ? "UPDATE dbo.Notice SET Status = 'sent', SendTime = SYSDATETIME() WHERE NoticeId = @NoticeId"
        : """
          UPDATE dbo.Notice
          SET RetryCount = RetryCount + 1,
              Status = CASE WHEN RetryCount + 1 >= @MaxRetry THEN 'failed' ELSE 'pending' END
          WHERE NoticeId = @NoticeId
          """, conn);
    update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    update.Parameters.Add("@MaxRetry", SqlDbType.Int).Value = maxRetry;
    update.ExecuteNonQuery();

    if (errcode == 0)
    {
        ok++;
        Console.WriteLine($"  通知 {noticeId} → {chatId}：成功");
    }
    else
    {
        fail++;
        int times = (int)n["RetryCount"] + 1;
        Console.WriteLine($"  通知 {noticeId} → {chatId ?? "(无)"}：失败 {errcode}，第 {times} 次{(times >= maxRetry ? "，不再重发" : "，下次重发")}");
    }

    // ⑥ 网络中断或 45009：剩下的通知不动，状态还是 pending，留给下次运行
    if (stop) { Console.WriteLine("  剩下的通知下次再发"); break; }

    if (chatId != null) await Task.Delay(600);   // 第 29 章：每条之间等一会儿
}
Console.WriteLine($"本次成功 {ok} 条，失败 {fail} 条");
