// Ch19Demo\Program.cs（第 1 步：上传一张图片，取得 media_id）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 把图片读成字节。sales-chart.png 放在项目文件夹里，和 Program.cs 在同一层
byte[] bytes = File.ReadAllBytes("sales-chart.png");
Console.WriteLine($"文件 sales-chart.png，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：放一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "sales-chart.png");

// ④ type=image 写在地址上；发 form 用 PostAsync，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString(json));

// ⑤ 成功时 errmsg 是空字符串，不是 ok，所以只看 errcode
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}（3 天内有效）");
