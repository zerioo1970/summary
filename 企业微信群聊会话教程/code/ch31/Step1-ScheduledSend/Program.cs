// Ch31Demo\Program.cs（第 1 步：给任务计划程序运行的版本：配置文件、日志文件、退出码）
// 发送逻辑和第 30 章第 3 步一样，改了三处：
//   ① 企业 ID、Secret、连接串从 appsettings.json 读，不写在代码里
//   ② 输出同时写进 logs\send-日期.log，没人看控制台时也能查
//   ③ 用 return 返回退出码：0 正常，1 有通知发送失败，2 取不到 access_token
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// ① 读配置。相对路径：在「当前目录」里找，所以任务计划程序必须设好「起始于」（31.3 节）
var config = JsonNode.Parse(File.ReadAllText("appsettings.json"))!;
string corpId = (string)config["CorpId"]!;
string secret = (string)config["Secret"]!;
string connStr = (string)config["ConnectionString"]!;
int maxRetry = (int)config["MaxRetry"]!;

// ② 日志：每天一个文件，追加写。同样是相对路径，写在当前目录下的 logs 文件夹
Directory.CreateDirectory("logs");
string logFile = Path.Combine("logs", $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 取 access_token（第 4 章讲过）。失败时返回退出码 2
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// 下面到循环结束，和第 30 章第 3 步相同，Console.WriteLine 换成了 Log
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Log($"开始运行，待发通知 {notices.Rows.Count} 条");

int ok = 0, fail = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    var find = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
    find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = find.ExecuteScalar() as string;

    int errcode;
    string errmsg;
    bool stop = false;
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
            errcode = -1;
            errmsg = "网络错误：" + ex.Message;
            stop = true;
        }
        if (errcode == 45009) stop = true;
    }

    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();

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
        Log($"  通知 {noticeId} → {chatId}：成功");
    }
    else
    {
        fail++;
        int times = (int)n["RetryCount"] + 1;
        Log($"  通知 {noticeId} → {chatId ?? "(无)"}：失败 {errcode} {errmsg}，第 {times} 次{(times >= maxRetry ? "，不再重发" : "，下次重发")}");
    }

    if (stop) { Log("  剩下的通知下次再发"); break; }
    if (chatId != null) await Task.Delay(600);
}

// ③ 退出码：任务计划程序的「上次运行结果」显示的就是它
Log($"运行结束，成功 {ok} 条，失败 {fail} 条");
return fail == 0 ? 0 : 1;
