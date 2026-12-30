// Ch23Demo\Program.cs（第 2 步：取链接，把二维码图片下载保存成文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 取二维码链接
var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={syncToken}&size_type=2");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string url = (string)result["join_qrcode"]!;
Console.WriteLine($"二维码链接：{url}");

// ③ 链接指向一张 PNG 图片。url 是完整地址，HttpClient 会忽略 BaseAddress 直接用它
byte[] png = await http.GetByteArrayAsync(url);

// ④ 原样写进文件。图片是二进制，用 WriteAllBytes，不能用 WriteAllText
File.WriteAllBytes("join_qrcode.png", png);
Console.WriteLine($"已保存 {png.Length} 字节到 {Path.GetFullPath("join_qrcode.png")}");
Console.WriteLine($"链接有效期 7 天，{DateTime.Now.AddDays(7):yyyy-MM-dd HH:mm} 以后不要再用这张图");
