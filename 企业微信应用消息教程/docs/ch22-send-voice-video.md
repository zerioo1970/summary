# 第 22 章 发语音和视频

> 返回 [目录](../README.md)

## 这一章解决什么问题

值班提醒想用一段录好的语音，产品培训想直接发一段操作演示视频。这两种消息和第 20、21 章的图片、文件一样，都是「先上传拿 media_id，再发送」。

区别在文件本身：**语音只收 AMR 格式**，手机录音软件和网上下载的音频大多是 MP3、M4A，直接上传会出问题；视频只收 MP4，而且可以多带一个标题和一段描述。这一章先给「值班人员」发一段语音，再给销售部发一段带标题的视频。

## 开始之前

- 前面几章你已经会了：
  - 第 11 章：`totag` 发给标签，标签 1「值班人员」是李四、赵六；
  - 第 19 章：上传临时素材；
  - 第 20 章：上传和发送串起来，type 和 msgtype 要一致。
- 准备两个文件放进 `D:\wecom-msg\Ch22Demo\`：`notice.amr`（3 秒的提示音）、`product-demo.mp4`（2 秒的测试视频）。配套代码 `code/ch22/Step1-SendVoice/`、`code/ch22/Step2-SendVideo/` 里有，生成命令在 `code/ch22/files/make-files.sh`（用 ffmpeg，借用《企业微信群聊会话教程》第 27 章的素材）。改坏 1 还要用到同一目录的 `notice.mp3`。
- 本章预计用时：45 分钟。

本章的新概念有两个：**语音消息 `voice`（AMR 格式）**、**视频消息 `video`（title、description）**。

---

## 22.1 语音和视频消息是什么

**白话定义**：

| 消息 | 请求里写什么 | 接收人看到什么 |
|---|---|---|
| 语音 `voice` | 只有 media_id | 一条语音，点一下播放 |
| 视频 `video` | media_id，可选 title、description | 一个视频封面，带标题和描述，点开播放 |

**用在什么场景**：

| 场景 | 用哪种 |
|---|---|
| 夜间值班提醒、紧急集合，一句话说清楚，希望对方听到 | 语音 |
| 领导的节日问候、简短口头通知 | 语音 |
| 产品操作演示、安全培训短片 | 视频 |
| 现场施工、设备故障的录像 | 视频 |

**什么时候不该用**：

| 情况 | 原因 | 更合适的做法 |
|---|---|---|
| 内容要被搜索、复制、存档 | 语音里的话搜不到、复制不了 | 文本（第 15 章）或文件（第 21 章） |
| 接收人在开会、在嘈杂的车间 | 语音不方便听 | 文本，或者语音后再补一条文本 |
| 语音超过 60 秒 | 语音素材播放长度不超过 60 秒 | 拆成几段，或者改成视频、文件 |
| 视频超过 10MB | 视频素材上限 10MB | 压缩，或者放到内部视频网站，用文本卡片发链接（第 17 章） |
| 语音内容敏感 | 语音消息的参数表里**没有 safe**，不能发保密语音 | 文字写成文件，用保密文件消息（第 21 章） |
| 紧急情况要确保对方接到 | 语音消息只是一条消息，对方不看就不知道 | 企业微信另有「紧急通知应用」打电话的接口，不在本书范围 |

### 原理：文件要先准备对

![四种素材消息：上传的限制和发送的字段](images/ch22-01-四种素材消息对比.png)

官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) 的限制（内容已转述）：

| 类型 | 格式 | 大小 | 其他 |
|---|---|---|---|
| 语音 voice | 仅支持 AMR | 2MB | 播放长度不超过 60 秒 |
| 视频 video | MP4 | 10MB | |
| 所有文件 | | 大于 5 个字节 | media_id 3 天有效 |

**AMR**（Adaptive Multi-Rate，一种为电话通话设计的语音压缩格式）只保留人声的频率，8000Hz 单声道。按最常用的 12.2kbit/s，每 20 毫秒一帧、每帧 32 字节，1 分钟约 96KB。所以 60 秒的 AMR 离 2MB 还远，**先碰到的总是 60 秒的限制**。

![同一段 3 秒提示音：MP3 和 AMR 的区别](images/ch22-03-MP3和AMR的区别.png)

手头只有 MP3 时，用 ffmpeg 转成 AMR（`code/ch22/files/make-files.sh` 里的命令，Windows 上用 gyan.dev 的 ffmpeg，essentials 版带 AMR 编码器，⚠ 未实机验证）：

```
PS D:\wecom-msg\Ch22Demo> ffmpeg -y -i notice.mp3 -ar 8000 -ac 1 -c:a libopencore_amrnb -b:a 12.2k notice.amr
```

| 参数 | 意思 |
|---|---|
| `-ar 8000` | 采样率 8000Hz，AMR-NB 只支持这个 |
| `-ac 1` | 单声道 |
| `-c:a libopencore_amrnb` | 用 AMR 窄带编码器 |
| `-b:a 12.2k` | 码率 12.2kbit/s，AMR-NB 的最高档 |

只改扩展名没用：把 `notice.mp3` 改名成 `notice.amr`，文件内容还是 MP3。AMR 文件开头固定是 6 个字节 `#!AMR` 加换行，练习 2 用它检查。

## 22.2 接口原始格式

地址和前几章一样：

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

### 语音消息

```json
{
  "totag": "1",
  "msgtype": "voice",
  "agentid": 1000002,
  "voice": {
    "media_id": "MEDIA_ID"
  },
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser / toparty / totag | 三者不能同时为空 | 接收人 |
| msgtype | 是 | 固定写 `voice` |
| agentid | 是 | 应用的 AgentId |
| voice.media_id | 是 | 语音的 media_id，上传时 `type=voice` |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查，第 26 章 |

注意：语音消息的请求示例和参数表里都**没有 safe**。核对了官方文档的语音消息一节，其他素材消息（图片、视频、文件）都有 safe，只有语音没有（第 21 章 21.4 的表）。

### 视频消息

```json
{
  "toparty": "2",
  "msgtype": "video",
  "agentid": 1000002,
  "video": {
    "media_id": "MEDIA_ID",
    "title": "Title",
    "description": "Description"
  },
  "safe": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| msgtype | 是 | 固定写 `video` |
| video.media_id | 是 | 视频的 media_id，上传时 `type=video` |
| video.title | 否 | 标题，不超过 128 个字节，超过会自动截断 |
| video.description | 否 | 描述，不超过 512 个字节，超过会自动截断 |
| safe | 否 | 0 可对外分享，1 不能分享且显示水印 |

128 字节按 UTF-8 算，一个汉字 3 字节，大约 42 个汉字（第 15 章）。超过不报错，只是后面的字看不到。

返回和其他消息类型一样（第 7 章）。格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。

用 curl 带假 token 实测（✅ 真实服务器，2026-12-17）：

```
$ curl -s -F "media=@notice.mp3" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=FAKE&type=voice"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466270555211280429661], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
$ curl -s -X POST -H "Content-Type: application/json" -d '{"toparty":"2","msgtype":"video","agentid":1000002,"video":{"media_id":"MEDIA_ID","title":"t"}}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466271499300929145004], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

上传 MP3 当语音，真实服务器先检查 token，没走到格式检查这一步。格式不对时真实服务器返回什么，要真实企业才能验证。

## 22.3 第 1 步：发语音

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch22Demo
```

把 `notice.amr` 复制到 `D:\wecom-msg\Ch22Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch22Demo\Program.cs（第 1 步：上传一段 AMR 语音 → 发给「值班人员」标签）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 语音素材：仅支持 AMR，不超过 2MB，播放长度不超过 60 秒（官方文档 90253）
string fileName = "notice.amr";
byte[] bytes = File.ReadAllBytes(fileName);
if (bytes.Length > 2 * 1024 * 1024) { Console.WriteLine($"{fileName} 有 {bytes.Length} 字节，语音不能超过 2MB"); return; }
// 估算时长：12.2kbit/s 的 AMR 每 20 毫秒一帧、每帧 32 字节，文件头 6 字节。别的码率不准，只作参考
double seconds = (bytes.Length - 6) / 32 * 0.02;
Console.WriteLine($"{fileName}：{bytes.Length} 字节，约 {seconds:F1} 秒");
if (seconds > 60) { Console.WriteLine("语音不能超过 60 秒"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=voice（第 19 章讲过）
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=voice", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 发语音消息：voice 里只有 media_id。语音消息没有 safe 参数（官方文档的参数表里没有）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1",                   // 标签「值班人员」：李四、赵六（第 11 章）
    msgtype = "voice",
    agentid = agentId,
    voice = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch22Demo> dotnet run
notice.amr：4838 字节，约 3.0 秒
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的发送请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"totag":"1","msgtype":"voice","agentid":1000002,"voice":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
[收到] lisi 李四  voice  notice.amr
[收到] zhaoliu 赵六  voice  notice.amr
```

标签「值班人员」的两个人收到了。⚠ 真实企业的成功输出和手机上的播放效果未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| 检查放在取 token 之前 | 文件太大、太长就不发请求 |
| `(bytes.Length - 6) / 32 * 0.02` | 估算时长：去掉 6 字节文件头，除以每帧 32 字节得到帧数，每帧 0.02 秒。`/ 32` 是整数除法，得到整帧数，再乘 `0.02` 变成 double |
| `{seconds:F1}` | 保留一位小数 |
| `type=voice` | 语音素材 |
| `voice = new { media_id = mediaId }` | 和 image 一样只有 media_id |
| 没写 `safe` | 语音消息没有这个参数 |
| `totag = "1"` | 发给标签。标签里不在可见范围内的人不会收到（第 11 章） |

估算只对 12.2kbit/s 的 AMR 准确。AMR-NB 有 8 档码率，每档每帧字节数不同；低码率的文件按这个公式会算短（⚠ 程序没有读每帧的帧头，严格的做法是逐帧读）。用 ffmpeg 按上面的命令转出来的都是 12.2kbit/s。

## 22.4 第 2 步：发视频

把 `product-demo.mp4` 复制到项目文件夹。`Program.cs` 整个替换成：

```csharp
// Ch22Demo\Program.cs（第 2 步：上传产品演示视频 → 带标题和描述发给销售部）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 视频素材：MP4，不超过 10MB（官方文档 90253）
string fileName = "product-demo.mp4";
byte[] bytes = File.ReadAllBytes(fileName);
if (bytes.Length > 10 * 1024 * 1024) { Console.WriteLine($"{fileName} 有 {bytes.Length} 字节，视频不能超过 10MB"); return; }

// 标题不超过 128 字节、描述不超过 512 字节，超过会被自动截断。按 UTF-8 算，一个汉字 3 字节（第 15 章）
string title = "US-300 超声设备开机演示";
string description = "2 分钟看懂开机自检和探头连接，客户现场演示前请先看一遍。";
int titleBytes = Encoding.UTF8.GetByteCount(title), descBytes = Encoding.UTF8.GetByteCount(description);
Console.WriteLine($"title {titleBytes} 字节，description {descBytes} 字节");
if (titleBytes > 128 || descBytes > 512) Console.WriteLine("超过的部分会被截断");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=video（第 19 章讲过）
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=video", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 发视频消息：video 里除了 media_id 还有可选的 title、description
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "video",
    agentid = agentId,
    video = new { media_id = mediaId, title, description },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch22Demo> dotnet run
title 31 字节，description 83 字节
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"video","agentid":1000002,"video":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","title":"US-300 超声设备开机演示","description":"2 分钟看懂开机自检和探头连接，客户现场演示前请先看一遍。"}}
[收到] zhangsan 张三  video  product-demo.mp4
[收到] lisi 李四  video  product-demo.mp4
[收到] wangwu 王五  video  product-demo.mp4
[收到] zhaoliu 赵六  video  product-demo.mp4
```

「US-300 超声设备开机演示」：英文、数字、空格各 1 字节共 7 字节，8 个汉字 24 字节，合计 31 字节。

### 手机上看到什么

![手机上的语音消息和视频消息](images/ch22-02-手机上的语音和视频.png)

示意图，实际界面以企业微信为准（⚠ 未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| `Encoding.UTF8.GetByteCount(title)` | 按字节算长度。`title.Length` 是字符数，汉字也算 1，和接口的限制对不上 |
| `int titleBytes = …, descBytes = …;` | 一行声明两个同类型变量 |
| 超长时只打印提示 | 接口会自动截断，不报错。练习 1 改成自己截断并加「…」 |
| `video = new { media_id = mediaId, title, description }` | `title` 是 `title = title` 的简写：匿名对象的属性名取变量名 |
| `type=video` | 视频素材 |

## 22.5 改坏一处试试

### 改坏 1：语音用了 MP3

手头只有 `notice.mp3`，直接拿来发：

```csharp
string fileName = "notice.mp3";
```

运行结果（模拟接口实测，默认设置）：

```
notice.mp3：24493 字节，约 15.3 秒
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

全部成功，因为模拟接口默认只检查文件大小，不看内容。15.3 秒也是错的：公式只对 AMR 有意义，这段 MP3 实际只有 3 秒。

打开模拟接口的格式检查开关 `MOCK_MEDIA_FORMAT=1`（`tools/mock/h_62_media_format.py`，语音要求文件以 `#!AMR` 开头）再运行：

```
notice.mp3：24493 字节，约 15.3 秒
上传失败：{"errcode":40004,"errmsg":"invalid media file type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40004"}
```

40004 在全局错误码里是「不合法的媒体文件类型」，说明是不满足上传的媒体文件限制。这个开关是模拟接口自己加的，⚠ 真实服务器对 MP3 当语音上传返回什么未实测：可能是 40004，也可能上传成功、发出去手机上放不出来。两种情况都要避免，所以程序自己在本地检查文件头（练习 2）。

### 改坏 2：用视频的 media_id 发语音消息

第 2 步上传的是视频，发送时 msgtype 写成了 voice：

```csharp
    msgtype = "voice",
    voice = new { media_id = mediaId },
```

运行结果（模拟接口实测）：

```
title 31 字节，description 83 字节
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

和第 20 章改坏 2 一样：素材类型和消息类型对不上，40007。全局错误码 40007 的帮助里举的例子正好是「发图片消息时不能用音频文件的 media_id」（内容已转述）。⚠ 真实服务器未实测。

### 改坏 3：语音超过 2MB

去掉第 1 步的两行本地检查（`if (bytes.Length > 2 * 1024 * 1024)` 和 `if (seconds > 60)`），换一个 2.1MB 的文件 `long-notice.amr`（实测时用 6 字节 AMR 文件头加 2200000 个零字节拼出来）：

```
long-notice.amr：2200006 字节，约 1375.0 秒
上传失败：{"errcode":45001,"errmsg":"media size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45001"}
```

45001 是「多媒体文件大小超过限制」。全局错误码这一条的帮助写的是「音频不可超过5M」，和上传文档的 2MB 对不上。本书以上传临时素材文档（90253）为准，它是这个接口专门的文档；全局错误码帮助里的 5M 为什么不同 ⚠ 未核实，真实服务器的界限也未实测。另外，按估算这段「语音」有 1375 秒，远超 60 秒；真实服务器检查时长时可能返回 45007「语音播放时间超过限制」（⚠ 未实测，模拟接口不检查时长）。

## 22.6 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 40004 | 不合法的媒体文件类型 | 语音传了 MP3、M4A；视频传了 AVI、MOV | 用 ffmpeg 转成 AMR、MP4 | 模拟接口（`MOCK_MEDIA_FORMAT=1`）；⚠ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制 | 语音超过 2MB、视频超过 10MB | 压缩或拆分 | 模拟接口；⚠ 真实服务器未实测 |
| 45007 | 语音播放时间超过限制 | 语音超过 60 秒 | 拆成几段 | ⚠ 未实测（模拟接口不检查） |
| 40007 | 不合法的 media_id 参数 | 用视频的 media_id 发语音，或 media_id 过期 | type 和 msgtype 一致，每次重新上传 | 模拟接口；⚠ 真实服务器未实测 |
| 无报错 | 视频标题显示不全 | title 超过 128 字节被截断 | 发送前按字节截断（练习 1） | 文档写明；⚠ 显示效果未实机验证 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

语音消息像**只收磁带的老式答录机**：

| 答录机 | 语音消息 |
|---|---|
| 只认一种磁带，CD 塞不进去 | 只认 AMR，MP3 不行 |
| 在 CD 外面贴一张「磁带」标签也塞不进去 | MP3 改扩展名成 .amr 还是 MP3 |
| 磁带一面只能录 60 秒 | 播放长度不超过 60 秒 |
| 录好就是声音，不能加文字说明 | voice 只有 media_id |

视频消息更像一张贴了标签的录像带：标签上写标题和说明（title、description），标签太小，写多了的字被剪掉。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 手机录的音频上传失败，或发出去放不出来 | 手机录音一般是 M4A、MP3，不是 AMR | 先用 ffmpeg 转成 AMR |
| 把 .mp3 改名成 .amr 还是不行 | 改扩展名不改内容 | 检查文件开头是不是 `#!AMR`（练习 2） |
| 给语音消息加 safe = 1 想保密 | 语音消息没有 safe 参数 | 敏感内容改成文字，用保密文件或保密文本发 |
| 视频标题后半截不见了 | title 超过 128 字节被自动截断，不报错 | 按 UTF-8 字节数算，自己截断加「…」 |
| 估算的语音时长和实际不符 | 公式只对 12.2kbit/s 的 AMR 成立 | 用 ffmpeg 统一转成 12.2k；或者用 ffprobe 读真实时长 |
| 2MB 的 AMR 怎么也录不满 | 12.2k 的 AMR 每分钟约 96KB，先碰到 60 秒限制 | 按时长检查，不只按大小检查 |

## 🎯 动手练习

### 练习 1：视频标题太长时自己截断

视频标题按「型号 + 设备名 + 更新日期 + 内容清单」拼出来，常常超过 128 字节。写一个程序，标题超过 128 字节时按字节截断，末尾加「…」，保证加上「…」后仍不超过 128 字节，而且不把一个汉字切成两半。

**验收标准**：

- 输出原标题和发送的标题各多少字节，发送的标题 ≤ 128 字节，以「…」结尾；
- 模拟接口收到的 title 是完整的汉字，没有乱码。

### 练习 2：按扩展名自动选消息类型

写一个程序，给张三依次发 `sales-chart.png`、`notice.amr`、`product-demo.mp4`、`销售日报.xlsx`（配套代码 `code/ch22/Answer2-AutoType/` 里都有）：

1. 按扩展名选 image、voice、video、file，按各自的大小上限检查；
2. voice 还要检查文件开头是 `#!AMR` 加换行；
3. 视频的 title 用文件名（不含扩展名）。

**验收标准**：

- 四个文件各输出一行「按 xxx 发送成功」；
- 把 `notice.mp3` 复制成 `fake.amr`，运行 `dotnet run -- fake.amr notice.amr`，fake.amr 输出「内容却不是 AMR，跳过」，notice.amr 照常发送。

卡住了看文末参考答案。

## 📌 一句话总结

语音只收 AMR、60 秒内且没有 safe；视频可带 title 和 description。

## 下一章

第 18 章的 news 图文要你自己有网站放正文。第 23 章 [mpnews 图文](ch23-send-mpnews.md) 把正文直接存进企业微信，还能发保密消息，封面图也是先上传拿 media_id。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：`EnumerateRunes()` 按「一个完整的字」遍历字符串（`Rune` 是 .NET Core 3.0 起的类型，一个 Rune 就是一个 Unicode 字符，包括 emoji 这种 `char` 装不下的字）。每加一个字就算一次「已有的字 + 这个字 + …」的字节数，超过 128 就停。截断函数写成文件末尾的本地静态函数，顶级语句程序里可以直接调用。

```csharp
// Ch22Demo\Program.cs（练习 1：视频标题按型号和日期拼出来，超过 128 字节时自己截断并加「…」）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string fileName = "product-demo.mp4";
string model = "US-300";
string title = $"{model} 超声设备开机演示（{DateTime.Today:yyyy-MM-dd} 更新，含探头连接、图像调节、故障代码说明和售后联系方式）";
string description = "客户现场演示前请先看一遍。";
string shortTitle = TrimToBytes(title, 128);
Console.WriteLine($"原标题 {Encoding.UTF8.GetByteCount(title)} 字节，发送的标题 {Encoding.UTF8.GetByteCount(shortTitle)} 字节：{shortTitle}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，type=video（第 19 章讲过）
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=video", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }

// ③ 发视频
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "video",
    agentid = agentId,
    video = new { media_id = (string)upJson["media_id"]!, title = shortTitle, description },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// 按 UTF-8 字节数截断：一个字一个字往上加，加上「…」（3 字节）会超就停。不会把一个汉字切成半个
static string TrimToBytes(string s, int max)
{
    if (Encoding.UTF8.GetByteCount(s) <= max) return s;
    var sb = new StringBuilder();
    foreach (var rune in s.EnumerateRunes())
    {
        if (Encoding.UTF8.GetByteCount(sb.ToString() + rune + "…") > max) break;
        sb.Append(rune);
    }
    return sb + "…";
}
```

模拟接口实测输出（2026-12-17 运行，标题里的日期随运行当天变化）：

```
原标题 129 字节，发送的标题 126 字节：US-300 超声设备开机演示（2026-12-17 更新，含探头连接、图像调节、故障代码说明和售后联系方…
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"video","agentid":1000002,"video":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","title":"US-300 超声设备开机演示（2026-12-17 更新，含探头连接、图像调节、故障代码说明和售后联系方…","description":"客户现场演示前请先看一遍。"}}
```

原标题只超了 1 字节，但「…」本身占 3 字节：去掉末尾的「）」还差 1 字节放不下「…」，所以要去掉「式）」两个字（6 字节）再加「…」，得到 126 字节。如果交给服务器截断，它会在 128 字节处切，不会加「…」，读的人不知道后面还有字。

### 练习 2 参考答案

思路：`switch` 表达式把扩展名一次映射成「类型 + 上限」两个值（元组）。voice 额外看前 6 个字节：`Encoding.ASCII.GetString(bytes, 0, 6)`。消息字段名随类型变，沿用第 20 章练习 2 的 `JsonObject` 写法；视频多加一个 title。文件名有中文（销售日报.xlsx），所以加上第 21 章的 `HeaderEncodingSelector`。

```csharp
// Ch22Demo\Program.cs（练习 2：按扩展名自动选 image、voice、video、file，并按各自的限制先检查）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string[] files = args.Length > 0 ? args : new[] { "sales-chart.png", "notice.amr", "product-demo.mp4", "销售日报.xlsx" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    byte[] bytes = File.ReadAllBytes(fileName);
    // 扩展名 → 素材类型和大小上限（官方文档 90253）
    (string kind, int limit) = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".png" => ("image", 10 * 1024 * 1024),
        ".amr" => ("voice", 2 * 1024 * 1024),
        ".mp4" => ("video", 10 * 1024 * 1024),
        _ => ("file", 20 * 1024 * 1024),
    };
    if (bytes.Length <= 5 || bytes.Length > limit) { Console.WriteLine($"{fileName}：{bytes.Length} 字节，{kind} 要大于 5 字节、不超过 {limit / 1024 / 1024}MB，跳过"); continue; }
    // 只看扩展名不够：MP3 改名成 .amr 也是 MP3。AMR 文件开头固定是 "#!AMR\n" 这 6 个字节
    if (kind == "voice" && Encoding.ASCII.GetString(bytes, 0, 6) != "#!AMR\n") { Console.WriteLine($"{fileName}：扩展名是 .amr，内容却不是 AMR，跳过"); continue; }

    // ② 上传（第 19 章讲过）
    var file = new ByteArrayContent(bytes);
    file.Headers.TryAddWithoutValidation("Content-Disposition",
        $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;   // 中文文件名（第 21 章）
    form.Add(file);

    var upResp = await http.PostAsync($"media/upload?access_token={token}&type={kind}", form);
    var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ 字段名随 kind 变，用 JsonObject（第 20 章练习 2）
    var content = new JsonObject { ["media_id"] = (string)upJson["media_id"]! };
    if (kind == "video") content["title"] = Path.GetFileNameWithoutExtension(fileName);
    var body = new JsonObject { ["touser"] = "zhangsan", ["msgtype"] = kind, ["agentid"] = agentId, [kind] = content };
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：按 {kind} 发送成功");
}
```

模拟接口实测输出：

```
sales-chart.png：按 image 发送成功
notice.amr：按 voice 发送成功
product-demo.mp4：按 video 发送成功
销售日报.xlsx：按 file 发送成功
```

模拟接口日志（`SHOWMOCK=1` 实测，节选）：

```
[收到] zhangsan 张三  image  sales-chart.png
[收到] zhangsan 张三  voice  notice.amr
[收到] zhangsan 张三  video  product-demo.mp4
[收到] zhangsan 张三  file  销售日报.xlsx
```

`dotnet run -- fake.amr notice.amr`（fake.amr 是 notice.mp3 的副本）实测：

```
fake.amr：扩展名是 .amr，内容却不是 AMR，跳过
notice.amr：按 voice 发送成功
```

文件头检查只适合 AMR 这种开头固定的格式。MP4 开头第 5–8 个字节是 `ftyp`，也可以照样检查；图片可以看 PNG、JPEG 的开头几个字节。
