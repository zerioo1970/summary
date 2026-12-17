// Ch11Demo\Program.cs（练习 1 参考答案：取 token 时网络出错，等 3 秒重试一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient
{
    BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"),
    Timeout = TimeSpan.FromSeconds(2)   // 演示用，正式程序用 30 秒左右
};

// 最多试 2 次：第 1 次失败后等 3 秒再试，第 2 次还失败就放弃
JsonNode? tokenJson = null;
for (int i = 1; i <= 2 && tokenJson == null; i++)
{
    try
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    }
    catch (HttpRequestException ex) { Console.WriteLine($"第 {i} 次请求失败：{ex.Message}"); }
    catch (TaskCanceledException ex) { Console.WriteLine($"第 {i} 次请求超时：{ex.Message}"); }

    if (tokenJson == null && i == 1) await Task.Delay(TimeSpan.FromSeconds(3));
}
if (tokenJson == null) { Console.WriteLine("两次都没收到回答，请检查网络后再运行"); return; }

// 收到回答以后，仍然按第 9 章判断 errcode
if ((int)tokenJson["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
Console.WriteLine($"取得 access_token，有效期 {tokenJson["expires_in"]} 秒");
