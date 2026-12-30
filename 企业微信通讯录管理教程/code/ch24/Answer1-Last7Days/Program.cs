// Ch24Demo\Program.cs（练习参考答案：查最近 7 天每天的活跃成员数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 从 7 天前查到昨天，按日期从早到晚输出；今天还没过完，不查
var counts = new List<int>();
for (int daysAgo = 7; daysAgo >= 1; daysAgo--)
{
    DateTime day = DateTime.Today.AddDays(-daysAgo);
    string date = day.ToString("yyyy-MM-dd");

    var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={syncToken}", new { date });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{date} 查询失败：{result.ToJsonString()}"); continue; }

    int count = (int)result["active_cnt"]!;
    counts.Add(count);
    // ddd 输出星期几的缩写；指定中文区域，在任何电脑上都显示「周一」这样的写法
    Console.WriteLine($"{date} {day.ToString("ddd", new System.Globalization.CultureInfo("zh-CN"))}  {count} 人");
}
if (counts.Count > 0)
    Console.WriteLine($"平均每天 {counts.Average():F1} 人");
