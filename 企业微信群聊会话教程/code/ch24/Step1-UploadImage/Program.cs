// Ch24Demo\Program.cs（第 1 步：上传一张图片，取得 media_id）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 把图片读成字节。sales-chart.png 放在项目文件夹里，和 Program.cs 在同一层
byte[] bytes = File.ReadAllBytes("sales-chart.png");
Console.WriteLine($"文件 sales-chart.png，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：装一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "sales-chart.png");

// ④ type=image 写在地址上；发 form 用 PostAsync，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;   // 成功时 errmsg 是空字符串，只看 errcode
Console.WriteLine($"上传成功，media_id：{result["media_id"]}");
