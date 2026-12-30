// Ch23Demo\Program.cs（练习参考答案：四种尺寸各下载一张，读出图片的宽和高）
using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

for (int size = 1; size <= 4; size++)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={syncToken}&size_type={size}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

    byte[] png = await http.GetByteArrayAsync((string)result["join_qrcode"]!);
    string file = $"join_qrcode_{size}.png";
    File.WriteAllBytes(file, png);

    // PNG 文件第 16～23 字节是宽和高，各 4 字节，高位在前（big-endian）
    int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
    int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
    Console.WriteLine($"size_type={size}：{width} x {height}，{png.Length} 字节，{file}");
}
