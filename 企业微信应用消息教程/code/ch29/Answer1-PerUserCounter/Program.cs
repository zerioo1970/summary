// Ch29Demo\Program.cs（练习 1：按人计数，某个人最近 60 秒满 30 条才等）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 记下每个人最近收到消息的时间；某人最近 60 秒内已经有 perMinute 条，就等到最早那条满 60 秒
int perMinute = 30;
var sent = new Dictionary<string, Queue<DateTime>>();
var watch = System.Diagnostics.Stopwatch.StartNew();

// 待发的提醒：张三 35 条，李四 3 条，交错排列
var items = new List<(string User, string Text)>();
for (int i = 1; i <= 35; i++)
{
    items.Add(("zhangsan", $"订单 DD20260305{i:000} 已发货。"));
    if (i % 10 == 0) items.Add(("lisi", $"第 {i / 10} 批样品已寄出。"));
}

foreach (var (user, text) in items)
{
    if (!sent.TryGetValue(user, out var times)) sent[user] = times = new Queue<DateTime>();
    while (times.Count > 0 && DateTime.Now - times.Peek() >= TimeSpan.FromSeconds(60)) times.Dequeue();   // 去掉 60 秒以前的
    if (times.Count >= perMinute)
    {
        var wait = times.Peek().AddSeconds(60.5) - DateTime.Now;   // 多等 0.5 秒余量
        Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] {user} 最近 60 秒已收 {times.Count} 条，等 {wait.TotalSeconds:0.0} 秒");
        await Task.Delay(wait);
        times.Dequeue();
    }

    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = user,
        msgtype = "text",
        agentid = agentId,
        text = new { content = text },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发给 {user} 失败：{result.ToJsonString(json)}"); return; }
    times.Enqueue(DateTime.Now);
}
Console.WriteLine($"[{watch.Elapsed.TotalSeconds:0.0} 秒] 全部发完：{string.Join("，", sent.Select(x => $"{x.Key} {items.Count(i => i.User == x.Key)} 条"))}");
