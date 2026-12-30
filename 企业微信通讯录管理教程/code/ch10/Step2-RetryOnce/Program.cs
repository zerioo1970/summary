// Ch10Demo\Program.cs（第 2 步：token 不能用了就重新取一次，再试一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 程序开始时取一次 token
string? syncToken = await GetToken();
if (syncToken == null) return;

// ② 逐个读成员。读的时候 token 可能过期
string[] userIds = ["zhangsan", "lisi", "wangwu", "zhaoliu", "sunqi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    int errcode = (int)user!["errcode"]!;

    // ③ 42001 过期、40014 无效：重新取一次 token，用新 token 把这个人再读一次
    if (errcode == 42001 || errcode == 40014)
    {
        Console.WriteLine($"{id}：token 不能用了（{errcode}），重新取 token 后重试");
        syncToken = await GetToken();
        if (syncToken == null) return;
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    }

    // ④ 重试以后还不是 0，就不是 token 的问题了，按第 9 章的写法结束
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");

    await Task.Delay(TimeSpan.FromSeconds(2));   // 演示用：假装每个人要处理 2 秒，正式程序删掉这一行
}

// 取 token 的几行写成本地函数，因为开头和重试时都要用
async Task<string?> GetToken()
{
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return null; }
    Console.WriteLine($"取得 access_token，有效期 {syncJson["expires_in"]} 秒");
    return (string)syncJson["access_token"]!;
}
