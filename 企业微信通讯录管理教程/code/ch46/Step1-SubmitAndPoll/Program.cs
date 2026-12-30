// Ch46Demo\Program.cs（第 1 步：提交导出任务，查询任务状态）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 导出接口用自建应用的 Secret（46.3）；通讯录同步的 Secret 从新加的 IP 调不了

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 生成 encoding_aeskey：43 个字符，只能用大小写字母和数字。每次导出都现生成一个
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
Console.WriteLine($"encoding_aeskey：{aesKey}");

// ② 提交导出任务。企业微信马上返回 jobid，文件在后台慢慢生成
var resp = await http.PostAsJsonAsync($"export/simple_user?access_token={appToken}", new { encoding_aeskey = aesKey });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(job!.ToJsonString());
if ((int)job["errcode"]! != 0) return;
string jobId = (string)job["jobid"]!;

// ③ 每秒查一次任务状态，status 是 2（完成）或 3（失败）就停，最多查 30 次
for (int i = 1; i <= 30; i++)
{
    await Task.Delay(1000);
    var result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={appToken}&jobid={jobId}");
    Console.WriteLine($"第 {i} 次查询：{result!.ToJsonString()}");
    if ((int)result["errcode"]! != 0) return;

    int status = (int)result["status"]!;
    if (status == 2 || status == 3) break;
}
