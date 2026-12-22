// Ch04Demo\Program.cs（练习 1 参考答案：本机网卡上的 IP 和企业微信看到的 IP 对比）
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// ① 本机每块网卡上的 IPv4 地址：这些是内网 IP（127.0.0.1 是本机自己，跳过）
Console.WriteLine("本机网卡上的 IP：");
foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
    foreach (var addr in nic.GetIPProperties().UnicastAddresses)
        if (addr.Address.AddressFamily == AddressFamily.InterNetwork && !addr.Address.ToString().StartsWith("127."))
            Console.WriteLine($"  {addr.Address}（网卡 {nic.Name}）");

// ② 企业微信看到的 IP：和第 1 步一样，从报错的 errmsg 里取
var http = new HttpClient();
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/gettoken");
string errmsg = (string)JsonNode.Parse(body)!["errmsg"]!;
var match = Regex.Match(errmsg, @"from ip: ([0-9.]+)");
Console.WriteLine($"企业微信看到的 IP：{(match.Success ? match.Groups[1].Value : "没取到")}");
Console.WriteLine("企业可信IP 里要填的是后面这一个");
