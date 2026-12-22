// Ch31Demo\Program.cs（练习 2：程序出错时写日志，退出码 3）
// 和第 1 步相比改了两处：
//   ① 配置文件和日志都按 exe 所在的文件夹找（AppContext.BaseDirectory），不依赖「起始于」
//   ② 整个程序包在 try/catch 里：任何异常都写进日志，退出码 3
// 退出码：0 正常，1 有通知发送失败，2 取不到 access_token，3 程序出错
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// ① exe 所在的文件夹，例如 D:\wecom-chat\publish\Ch31Demo\。不管当前目录是哪里，它都不变
string baseDir = AppContext.BaseDirectory;

// 日志要最先准备好：后面读配置出错，也要能写进日志
Directory.CreateDirectory(Path.Combine(baseDir, "logs"));
string logFile = Path.Combine(baseDir, "logs", $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

// ② 从这里到最后都包在 try 里
try
{
    var config = JsonNode.Parse(File.ReadAllText(Path.Combine(baseDir, "appsettings.json")))!;
    string corpId = (string)config["CorpId"]!;
    string secret = (string)config["Secret"]!;
    string connStr = (string)config["ConnectionString"]!;
    int maxRetry = (int)config["MaxRetry"]!;

    var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
    // 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
    var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // 取 access_token（第 4 章讲过）。失败时返回退出码 2
    var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
    string token = (string)tokenJson["access_token"]!;

    using var conn = new SqlConnection(connStr);
    conn.Open();

    // 下面和第 1 步相同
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

    Log($"运行结束，成功 {ok} 条，失败 {fail} 条");
    return fail == 0 ? 0 : 1;
}
catch (Exception ex)
{
    // 找不到配置文件、数据库连不上、取 token 时网络断了……都到这里。
    // ex.ToString() 包含异常类型、信息和出错的行号
    Log("程序出错：" + ex);
    return 3;
}
