# 第 27 章 发语音和视频

## 这一章解决什么问题

有些通知用文字说不清楚：新产品的操作演示、展会现场的一段视频、领导的一段口头通知。这一章把视频和语音发到群里。

发视频、发语音和第 25 章发图片、第 26 章发文件是同一个流程：先用 `media/upload` 上传换 media_id，再用 `appchat/send` 发出去。代码几乎不用改，**麻烦在文件本身**：语音只收 AMR 格式、不超过 60 秒，手机录音和 MP3 都要先转换。这一章重点讲这一点，代码只讲和前两章不同的地方。

## 开始之前

- 前面几章你已经会了：
  - 第 24 章：用 `MultipartFormDataContent` 调 `media/upload` 上传临时素材，取得 media_id（文件那一部分的名字必须是 `media`）；
  - 第 25 章：上传 → 发送两次调用串起来，发图片；
  - 第 26 章：发文件，`safe = 1` 保密消息。
- 本章的程序直接沿用第 25 章的上传写法（照官方示例写各个头，第 24 章第 2 步），往模拟接口里已有的群 `proj2026`（2026年超声项目群）发消息。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。转换语音和视频格式还要一个免费工具 ffmpeg（27.2 节讲怎样装）。
- 本章预计用时：50 分钟。

本章的新概念有两个：**`voice`**（语音消息）、**`video`**（视频消息）。

---

## 27.1 和发图片的不同之处

**白话定义**：

| 消息 | 是什么 | 群里看到什么 |
|---|---|---|
| 语音消息（voice） | 一段 AMR 格式的录音，最长 60 秒 | 一个语音条，点一下播放，和同事在群里按住说话发的语音一样（⚠ 未实机验证） |
| 视频消息（video） | 一个 MP4 视频，最大 10MB，可以带标题和描述 | 视频画面和标题，点开播放（⚠ 未实机验证） |

四种「先上传再发送」的消息放在一起比，流程完全相同，只差在文件格式和消息里的字段：

![四种要先上传的消息：流程相同，差在格式和字段](images/ch27-01-四种素材消息对比.png)

和第 25 章发图片比，代码里要改的只有三处：

| 改哪里 | 图片（第 25 章） | 视频 | 语音 |
|---|---|---|---|
| 上传地址的 type | `type=image` | `type=video` | `type=voice` |
| 发送的 msgtype 和同名字段 | `image = new { media_id }` | `video = new { media_id, title, description }` | `voice = new { media_id }` |
| 文件 | JPG、PNG | MP4 | **只能是 AMR** |

**用在什么场景**：

| 场景 | 用哪种 |
|---|---|
| 新产品操作演示、培训短片，让项目组成员在手机上直接看 | 视频 |
| 展会、工地现场拍的一小段视频 | 视频 |
| 一段 1 分钟以内的口头通知，比如值班提醒 | 语音 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 视频超过 10MB（手机拍 1 分钟的 1080p 视频一般就超过了） | 先压缩（27.2 节），压不下来就放到公司视频平台或微盘，往群里发链接（第 22 章文本卡片） |
| 录音超过 60 秒 | 拆成几段，或者转成 MP3 按第 26 章当文件发（成员要下载后播放） |
| 通知里有数字、日期、地址，要让人看清、能复制 | 用文字（第 19、21 章）。语音没法搜索、不能复制，嘈杂环境里也听不了 |
| 要发给某几个人，不是群 | 用应用消息直接发给个人（第 1 章 1.4 节） |

## 27.2 原理：文件要先准备对

### 官方的格式和大小限制

来源：[上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)（内容已转述）。

| type | 大小上限 | 格式 | 其他 |
|---|---|---|---|
| voice | 2MB | **仅支持 AMR** | 播放长度不超过 60 秒 |
| video | 10MB | 支持 MP4 | |
| 所有类型 | 必须大于 5 个字节 | | |

全局错误码文档里还有两条相关的说明（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）：45001「多媒体文件大小超过限制」的帮助里写的是「音频不可超过 5M」，和上传文档的 2MB 不一致（⚠ 未核实以哪个为准，按 2MB 准备最稳妥）；45007「语音播放时间超过限制」，语音不能超过 60 秒。

### AMR 是什么，为什么 2MB 用不满

AMR（Adaptive Multi-Rate，自适应多速率）是手机通话用的一种语音编码，只录人声频率，所以文件很小。最常见的 AMR-NB（窄带）固定是 8000Hz 采样、单声道，最高 12.2kbit/s。

本章测试文件 `notice.amr` 是 3 秒、4838 字节，算下来每秒约 1.6KB。60 秒的 AMR 约 94KB，离 2MB 上限差 20 多倍。所以**对语音来说，真正卡住你的是 60 秒，不是 2MB**。

⚠ 官方文档只写了「AMR」，没有说 AMR-WB（宽带，16000Hz）收不收，未核实。本书按 AMR-NB 准备。

### 把 MP3 转成 AMR

手机录音一般是 M4A，网上下载的一般是 MP3，都要转换。最可靠的免费工具是 **ffmpeg**（一个命令行音视频转换工具，开源，很多软件内部就用它）。

**在 Windows 上安装**（⚠ 以下 Windows 操作未实机验证）：

1. 打开 ffmpeg 官网 `https://ffmpeg.org/download.html`，在 Windows 一栏选「Windows builds from gyan.dev」，进入 `https://www.gyan.dev/ffmpeg/builds/`。
2. 下载 `ffmpeg-release-essentials.zip`。gyan.dev 的页面写明 essentials 版就包含 `libopencore-amrnb`（AMR 编码器）和 `libx264`（H.264 视频编码器），本章两个都要用。
3. 解压到 `D:\tools\ffmpeg`，`ffmpeg.exe` 在里面的 `bin` 文件夹。
4. 在 PowerShell 里运行 `D:\tools\ffmpeg\bin\ffmpeg.exe -hide_banner -encoders | findstr amr`，能看到 `libopencore_amrnb` 一行就对了。

也可以用 Windows 自带的包管理器安装：`winget install Gyan.FFmpeg`（⚠ 包名未核实）。

**转换命令**：

```
PS D:\wecom-chat\Ch27Demo> D:\tools\ffmpeg\bin\ffmpeg.exe -i notice.mp3 -t 58 -ar 8000 -ac 1 -c:a libopencore_amrnb -b:a 12.2k notice.amr
```

| 参数 | 作用 |
|---|---|
| `-i notice.mp3` | 输入文件。M4A、WAV 也一样写 |
| `-t 58` | 只取前 58 秒。离 60 秒留 2 秒余量 |
| `-ar 8000` | 采样率改成 8000Hz。**AMR-NB 只支持 8000Hz，不写这个参数会转换失败** |
| `-ac 1` | 改成单声道 |
| `-c:a libopencore_amrnb` | 用 AMR-NB 编码器 |
| `-b:a 12.2k` | 码率 12.2kbit/s，AMR-NB 里音质最好的一档 |
| `notice.amr` | 输出文件 |

这条命令在沙箱里用 ffmpeg 7.0.2（Linux 静态版）实测过：3 秒的 MP3 转出 4838 字节的 AMR。75 秒的录音加 `-t 59` 转出 94438 字节，按 AMR 的帧数算正好 59 秒。注意 ffmpeg 自己显示的 `Duration` 是按码率估的，实测显示 `00:01:00.92`，比真实长度多，不要被它吓到。

去掉 `-ar 8000` 再转，实测报错：

```
[libopencore_amrnb @ 0x164f2c80] Only 8000Hz sample rate supported
...
Conversion failed!
```

把 `.mp3` 直接改名成 `.amr` 是常见错误，**改名不会改变文件内容**。AMR 文件的前 6 个字节一定是 `#!AMR` 加一个换行，MP3 文件开头一般是 `ID3`。第 2 步的程序就靠这 6 个字节在上传前先检查：

![语音怎样准备：先转成 AMR，再上传](images/ch27-02-语音怎样准备.png)

### 视频超过 10MB 时压缩

手机拍的视频一般是 MP4，格式没问题，常见问题是太大。用 ffmpeg 压成 720p：

```
PS D:\wecom-chat\Ch27Demo> D:\tools\ffmpeg\bin\ffmpeg.exe -i 原视频.mov -c:v libx264 -crf 28 -preset medium -vf "scale=-2:720" -c:a aac -b:a 96k -movflags +faststart product-demo.mp4
```

| 参数 | 作用 |
|---|---|
| `-c:v libx264` | 视频编码用 H.264，手机都能播 |
| `-crf 28` | 画质。数字越大文件越小、画面越糊，23 到 30 之间试 |
| `-vf "scale=-2:720"` | 高度缩到 720，宽度按比例算 |
| `-c:a aac -b:a 96k` | 声音用 AAC 编码，96kbit/s |
| `-movflags +faststart` | 把索引信息放到文件开头，边下载边播放 |

这条命令在沙箱里实测能正常输出 H.264 + AAC 的 MP4。⚠ 官方文档只写了「支持 MP4」，没写编码要求；H.264 + AAC 是手机上兼容性最好的组合，企业微信是否支持其他编码（如 H.265）未核实。

压缩后的大小大约是「码率 × 时长」。按 1.5Mbit/s 估算，10MB 能放下 50 秒左右的 720p 视频（⚠ 估算，实际取决于画面内容）。

### 两次调用

```mermaid
graph TB
    A["ffmpeg 准备文件<br/>AMR ≤60 秒 / MP4 ≤10MB"] --> B["media/upload<br/>type=voice 或 type=video"]
    B --> C{"errcode 是 0？"}
    C -- 不是 --> D["打印返回，结束"]
    C -- 是 --> E["appchat/send<br/>msgtype=voice 或 video"]
    E --> F["群成员手机上<br/>看到语音条或视频"]
```

## 27.3 接口原始格式

上传接口和第 24 章完全一样，只是地址上的 type 换成 `voice` 或 `video`：

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=ACCESS_TOKEN&type=video
```

发送接口：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

### 视频消息的请求体

```json
{
  "chatid": "proj2026",
  "msgtype": "video",
  "video": {
    "media_id": "MEDIA_ID",
    "title": "US-2026 超声探头操作演示",
    "description": "新品培训第 1 讲，请在周五前看完"
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的 chatid |
| msgtype | 是 | 固定写 `video` |
| video.media_id | 是 | 上传 `type=video` 得到的 media_id |
| video.title | 否 | 视频标题，**不超过 128 个字节**，超过自动截断。中文一个字 3 个字节，大约 42 个汉字 |
| video.description | 否 | 视频描述，**不超过 512 个字节**，超过自动截断，大约 170 个汉字 |
| safe | 否 | 0 普通消息（默认），1 保密消息（第 26 章） |

### 语音消息的请求体

```json
{
  "chatid": "proj2026",
  "msgtype": "voice",
  "voice": {
    "media_id": "MEDIA_ID"
  }
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的 chatid |
| msgtype | 是 | 固定写 `voice` |
| voice.media_id | 是 | 上传 `type=voice` 得到的 media_id |

官方文档里语音消息的示例和参数表都**没有 `safe` 字段**，其他几种消息都有。语音消息传 `safe = 1` 会怎样，⚠ 未核实。

### 返回

```json
{ "errcode": 0, "errmsg": "ok" }
```

和其他消息一样，只看 errcode。格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)（内容已转述）。

**权限和限制**：和第 19 章一样，只能发到本应用建的群；发送频率限制见第 29 章。

## 27.4 第 1 步：发视频

### 准备

1. 建项目 `Ch27Demo`（在 VS 2026 里新建控制台应用，步骤见第 4 章，⚠ VS 界面操作未实机验证），或者用命令行：

   ```
   PS D:\wecom-chat> dotnet new console -n Ch27Demo
   ```

2. 准备一个 10MB 以内的 MP4 视频，改名 `product-demo.mp4`，放进 `D:\wecom-chat\Ch27Demo\`（和 `Program.cs` 同一层）。本书配套代码的 `code/ch27/files/` 里有一个 2 秒、24599 字节的测试视频，是用 ffmpeg 生成的（命令在同目录的 `make-files.sh` 里），可以直接用。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch27Demo\Program.cs（第 1 步：上传视频 → 发到 2026年超声项目群）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传视频：和第 25 章上传图片的写法一样，只换了文件名和地址上的 type=video
string fileName = "product-demo.mp4";
byte[] bytes = File.ReadAllBytes(fileName);
Console.WriteLine($"文件 {fileName}，{bytes.Length} 字节");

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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 发视频：video 里除了 media_id，还可以带标题和描述（都可以不写）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "video",
    video = new
    {
        media_id = mediaId,
        title = "US-2026 超声探头操作演示",              // 不超过 128 个字节，超过自动截断
        description = "新品培训第 1 讲，请在周五前看完",   // 不超过 512 个字节，超过自动截断
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② 视频已发到 proj2026（2026年超声项目群）");
```

### 运行

```
PS D:\wecom-chat\Ch27Demo> dotnet run
```

一定要在项目文件夹里运行，程序用相对路径读 `product-demo.mp4`（第 24 章讲过）。

### 运行结果（模拟接口实测）

```
文件 product-demo.mp4，24599 字节
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 视频已发到 proj2026（2026年超声项目群）
```

模拟接口收到的发送请求体（中文被转成了 `\uXXXX`，原因见第 5 章 5.4 节，服务器能正确识别）：

```
{"chatid":"proj2026","msgtype":"video","video":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","title":"US-2026 \u8D85\u58F0\u63A2\u5934\u64CD\u4F5C\u6F14\u793A","description":"\u65B0\u54C1\u57F9\u8BAD\u7B2C 1 \u8BB2\uFF0C\u8BF7\u5728\u5468\u4E94\u524D\u770B\u5B8C"}}
```

⚠ 真实企业的成功输出未实机验证，media_id 是一长串随机字符。

### 群里看到什么

![群成员手机上看到的视频和语音消息](images/ch27-03-手机显示示意图.png)

示意图，实际界面以企业微信为准。⚠ 未实机验证：标题、描述在手机上的显示位置，视频封面取哪一帧。

### 拆解

和第 25 章相比，只有下面几行不同：

| 代码 | 作用 |
|---|---|
| `string fileName = "product-demo.mp4";` | 文件名放进变量，读文件和写 `filename=` 用同一个值。filename 决定群里显示的文件名（第 24 章） |
| `&type=video` | 上传时告诉服务器这是视频。type 写错了，上传这一步可能就失败，或者发送时 media_id 类型对不上（27.6 改坏 3） |
| `msgtype = "video"` 和 `video = new { … }` | msgtype 的值和同名字段要一致，第 25 章讲过 |
| `title`、`description` | 视频独有的两个字段，都可以不写。超长时服务器自动截断，**不报错**，所以想让人看全，要自己控制长度（练习 1） |

## 27.5 第 2 步：发语音

### 准备

准备一段 60 秒以内的录音，按 27.2 节转成 `notice.amr`，放进项目文件夹。配套代码的 `code/ch27/files/` 里有一个 3 秒的 `notice.amr`（4838 字节）和转换前的 `notice.mp3`（24493 字节），都是用 `make-files.sh` 里的命令生成的。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch27Demo\Program.cs（第 2 步：检查是不是 AMR → 上传语音 → 发到 2026年超声项目群）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读文件，先在本地检查：AMR 文件的前 6 个字节一定是 "#!AMR\n"。
//    只把 .mp3 改名成 .amr 的文件过不了这一关，不用等服务器报错
string fileName = "notice.amr";
byte[] bytes = File.ReadAllBytes(fileName);
Console.WriteLine($"文件 {fileName}，{bytes.Length} 字节");
if (bytes.Length < 6 || Encoding.ASCII.GetString(bytes, 0, 6) != "#!AMR\n")
{
    Console.WriteLine($"{fileName} 不是 AMR 文件，企业微信的语音只支持 AMR，先用 ffmpeg 转换（27.2 节）");
    return;
}

// ③ 上传语音：写法同第 1 步，地址上 type=voice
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ④ 发语音：voice 里只有 media_id。官方示例里语音消息没有 safe 字段
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "voice",
    voice = new { media_id = mediaId },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② 语音已发到 proj2026（2026年超声项目群）");
```

### 运行结果（模拟接口实测）

```
文件 notice.amr，4838 字节
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 语音已发到 proj2026（2026年超声项目群）
```

⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `Encoding.ASCII.GetString(bytes, 0, 6)` | 把文件的前 6 个字节当成英文字符读出来。真的 AMR 文件读出来是 `#!AMR\n` |
| `bytes.Length < 6 \|\| …` | 文件不到 6 个字节时不能读前 6 个，先判断长度。`\|\|` 左边成立就不再算右边 |
| 检查不通过就 `return` | 在本地就发现格式不对，不用浪费一次上传；报错信息也比服务器的错误码好懂 |
| `&type=voice` | 上传时告诉服务器这是语音 |
| `voice = new { media_id = mediaId }` | 语音消息里只有 media_id 一个字段 |

本地检查只看了文件头，**没有检查时长**。时长靠转换时的 `-t 58` 保证。

用文件头判断文件类型的做法很常见，叫「魔数」（magic number）：PNG 文件开头是 `\x89PNG`，PDF 开头是 `%PDF`，ZIP（也包括 xlsx、docx）开头是 `PK`。比看扩展名可靠。

## 27.6 改坏一处试试

### 改坏 1：语音用了 MP3

把第 2 步的文件名改成 `notice.mp3`：

```csharp
string fileName = "notice.mp3";
```

运行结果（模拟接口实测）：

```
文件 notice.mp3，24493 字节
notice.mp3 不是 AMR 文件，企业微信的语音只支持 AMR，先用 ffmpeg 转换（27.2 节）
```

本地检查拦住了。如果再把检查的那个 `if` 整段删掉，MP3 就会被上传。本书的模拟接口默认只检查文件大小，不看格式，所以照样「上传成功、发送成功」。打开模拟接口的格式检查开关 `MOCK_MEDIA_CHECK=1`（本章新增，`tools/mock/h_27_media_check.py`，按文件头判断）再运行（模拟接口实测）：

```
文件 notice.mp3，24493 字节
上传失败：{"errcode":40004,"errmsg":"invalid media file type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40004"}
```

40004 在全局错误码文档里的说明是「不合法的媒体文件类型」。⚠ 真实服务器用 MP3 上传 `type=voice` 时返回哪个错误码、是在上传时还是在发送时报错，需要真实企业，未实测。模拟接口的 errmsg 原文是模拟接口自己写的。

### 改坏 2：把 MP3 改名成 .amr

把 `notice.mp3` 复制一份，改名成 `notice.amr`，覆盖原来的文件，代码不改，运行（模拟接口实测）：

```
文件 notice.amr，24493 字节
notice.amr 不是 AMR 文件，企业微信的语音只支持 AMR，先用 ffmpeg 转换（27.2 节）
```

扩展名对了，文件头还是 MP3 的 `ID3`，检查照样拦住。只看扩展名的程序在这里会把错误的文件传上去。试完把真正的 `notice.amr` 放回来。

### 改坏 3：用视频的 media_id 发语音消息

在第 1 步里只改发送部分，把 `msgtype = "video"` 改成 `"voice"`，`video = new` 改成 `voice = new`（上传的还是视频）。打开 `MOCK_MEDIA_CHECK=1` 运行（模拟接口实测）：

```
文件 product-demo.mp4，24599 字节
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

40007「不合法的media_id参数」。全局错误码文档里 40007 的帮助写明：媒体文件类型要符合接口要求，比如发图片消息不能用音频文件的 media_id（内容已转述）。所以**上传的 type 和发送的 msgtype 要一致**。不打开开关时模拟接口不检查类型，会返回成功；⚠ 真实服务器的返回未实测。

### 改坏 4：视频超过 10MB

把 `product-demo.mp4` 换成一个 11000000 字节的文件，运行第 1 步（模拟接口实测）：

```
文件 product-demo.mp4，11000000 字节
上传失败：{"errcode":45001,"errmsg":"media size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45001"}
```

45001「多媒体文件大小超过限制」。按 27.2 节压缩后再发。⚠ 真实服务器的返回未实测。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token 调本章的两个接口：

```
$ curl -s -F "media=@notice.amr" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=abc123&type=voice"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455892183701062990878], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}

$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"proj2026","msgtype":"voice","voice":{"media_id":"x"}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455894227224077829203], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}

$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"proj2026","msgtype":"video","video":{"media_id":"x","title":"t"}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797455894353653471055430], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

用 MP3 上传 `type=voice` 也是 40014：凭证不对，服务器不看文件。这是在 Linux 沙箱里用 curl 实测的，Windows 上的 `curl.exe` 输出相同（引号写法不同，见第 1 章）。本章 4 个程序直接连真实服务器运行，都在取 token 时得到 40013（示例企业 ID 是假的），✅ 真实服务器实测。

## 27.7 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 程序输出「不是 AMR 文件」 | 文件不是 AMR，或者是改了扩展名的 MP3 | 按 27.2 节用 ffmpeg 转换 | ✅ 模拟接口 |
| ffmpeg 报 `Only 8000Hz sample rate supported` | 没写 `-ar 8000` | 加上 `-ar 8000 -ac 1` | ✅ 沙箱实测 ffmpeg |
| ffmpeg 报 `Unknown encoder 'libopencore_amrnb'`（⚠ 原文未实测） | 下载的 ffmpeg 版本不带 AMR 编码器 | 换 gyan.dev 的 essentials 或 full 版 | ⚠ 未实测 |
| 40004 不合法的媒体文件类型 | 语音不是 AMR、视频不是 MP4 | 转换格式 | 模拟接口（`MOCK_MEDIA_CHECK=1`）；⚠ 真实服务器未实测 |
| 45001 多媒体文件大小超过限制 | 视频超过 10MB、语音超过 2MB | 压缩视频；语音一般不会超 | 模拟接口；⚠ 真实服务器未实测 |
| 45007 语音播放时间超过限制 | 语音超过 60 秒 | 转换时加 `-t 58` | ⚠ 未实测（取自全局错误码文档） |
| 40006 不合法的文件大小 | 文件不超过 5 个字节（例如空文件） | 检查文件路径和内容 | ⚠ 真实服务器未实测（第 24 章模拟接口实测过） |
| 40007 不合法的media_id参数 | media_id 写错、超过 3 天，或者上传的 type 和发送的 msgtype 不一致 | 重新上传；type 和 msgtype 写成同一个值 | 模拟接口（`MOCK_MEDIA_CHECK=1`）；⚠ 真实服务器未实测 |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 4 章 | ✅ 真实服务器 |
| 视频标题在群里显示不全 | 标题超过 128 个字节被截断，接口不报错 | 发之前用 `Encoding.UTF8.GetByteCount` 算（练习 1） | ⚠ 显示效果未实机验证 |

---

## 🧱 类比

上传语音像往 SQL Server 里 `INSERT` 一个有 `CHECK` 约束的列：列定义说只收 AMR、60 秒以内，你塞一个 MP3 进去，数据库不会帮你转换，只会拒绝。改扩展名就像把字符串 `'abc'` 的列名改成 `Amount`，类型还是字符串。

| SQL Server | 发语音 |
|---|---|
| 列的数据类型和 `CHECK` 约束 | 「仅支持 AMR、不超过 60 秒」 |
| 插入前在程序里先校验，不等数据库报错 | 第 2 步上传前先看文件头 |
| `CAST`/`CONVERT` 先转换类型再插入 | 用 ffmpeg 先转成 AMR 再上传 |
| 外键指向的表不对 | 用视频的 media_id 发语音消息（40007） |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 手机录音直接上传当语音，失败 | 手机录音一般是 M4A，不是 AMR | 用 ffmpeg 转成 AMR |
| 把 .mp3 改成 .amr 还是失败 | 改名不改内容 | 用 ffmpeg 转换；程序里检查文件头（第 2 步） |
| ffmpeg 转 AMR 报错 | AMR-NB 只支持 8000Hz、单声道 | 加 `-ar 8000 -ac 1` |
| ffmpeg 显示转出来的 AMR 是 1 分 0.92 秒，担心超时 | ffmpeg 对 AMR 时长是按码率估算的，实测比真实长度多约 2 秒 | 以 `-t` 截取的秒数为准，留 2 秒余量 |
| 手机拍的 1 分钟视频传不上去 | 1080p 视频 1 分钟一般超过 10MB | 用 27.2 节的命令压到 720p |
| 视频标题被截掉一半 | 超过 128 个字节自动截断，不报错 | 标题控制在 40 个汉字以内 |

## 🎯 动手练习

### 练习 1：视频标题写上产品型号

改第 1 步的程序：产品型号从命令行参数读（`dotnet run -- US-3000`），不给参数时用 `US-2026`；标题是「型号 + 超声探头操作演示」。发送前算标题的字节数，超过 128 个字节就提示并结束，不发送。

**验收标准**：

- `dotnet run -- US-3000` 输出 `标题：US-3000 超声探头操作演示（32 字节）` 和发送成功的提示；
- 型号写成一个很长的字符串，让标题超过 128 个字节，程序输出提示后结束，模拟接口没有收到 `appchat/send` 请求。

### 练习 2：按扩展名自动选择 type

写一个程序，文件名从命令行参数读，按扩展名决定上传的 type：`.amr` 是 voice，`.mp4` 是 video，`.jpg`、`.jpeg`、`.png` 是 image，其他都是 file；上传后按同一种类型发到 proj2026。视频的标题用文件名（不含扩展名）。

**验收标准**：

- 分别用 `product-demo.mp4`、`notice.amr`、`notice.mp3` 运行，输出的 type 依次是 video、voice、file，三次都发送成功；
- 打印出的请求体里，msgtype 的值和同名字段的名字一致，只有视频带 title。

提示：请求体的字段名要跟着 type 变，匿名对象写不出来，用 `JsonObject`。

卡住了看文末参考答案。

## 📌 一句话总结

语音和视频照发图片的流程走，语音先转成 60 秒内的 AMR。

## 下一章

第 23 章的 news 图文要求文章放在你自己的网站上。如果没有网站呢？第 28 章讲 mpnews：正文直接存在企业微信里。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先拼标题，用 `Encoding.UTF8.GetByteCount` 算字节数，超了就结束，不再取 token、上传；没超就按第 1 步上传和发送。匿名对象里写 `title,` 等于写 `title = title,`（C# 用变量名当属性名）。

```csharp
// Ch27Demo\Program.cs（练习 1：视频标题写上产品型号）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 产品型号从命令行参数读：dotnet run -- US-3000；不给参数时用 US-2026
string model = args.Length > 0 ? args[0] : "US-2026";
string title = $"{model} 超声探头操作演示";

// 标题超过 128 个字节会被服务器截断，先在本地算一下（中文一个字 3 个字节）
int titleBytes = Encoding.UTF8.GetByteCount(title);
Console.WriteLine($"标题：{title}（{titleBytes} 字节）");
if (titleBytes > 128) { Console.WriteLine("标题超过 128 个字节，群里会显示不全，请缩短"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传视频（同第 1 步）
string fileName = "product-demo.mp4";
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 发视频，标题用上面拼好的字符串
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "video",
    video = new
    {
        media_id = mediaId,
        title,                                         // 等于 title = title
        description = $"{model} 新品培训，请在周五前看完",
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"已发到 proj2026：{title}");
```

模拟接口实测输出：

```
PS D:\wecom-chat\Ch27Demo> dotnet run -- US-3000
标题：US-3000 超声探头操作演示（32 字节）
已发到 proj2026：US-3000 超声探头操作演示
```

型号写成一个 40 多个字的长字符串时（模拟接口实测）：

```
标题：US-2026超声探头第二代高频线阵加长版本专用于血管与浅表器官检查的型号说明文字再长一点 超声探头操作演示（146 字节）
标题超过 128 个字节，群里会显示不全，请缩短
```

32 字节 = 「US-3000 」8 个英文字符和空格，加 8 个汉字 × 3 字节。字节数检查放在取 token 之前，标题不合格时一个请求都不发。

### 练习 2 参考答案

思路：用 `switch` 表达式把扩展名映射成 type。上传的 type 和发送的 msgtype 用同一个字符串（改坏 3 讲过要一致）。请求体里字段名 `[type]` 是变量，用 `JsonObject` 拼；只有视频才加 title。

```csharp
// Ch27Demo\Program.cs（练习 2：按扩展名自动选择 type，上传后发到群里）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// 文件名从命令行参数读：dotnet run -- notice.amr
string fileName = args.Length > 0 ? args[0] : "product-demo.mp4";

// 扩展名 → 素材类型。四种 type 恰好和 msgtype 同名，上传和发送用同一个字符串
string type = Path.GetExtension(fileName).ToLowerInvariant() switch
{
    ".amr" => "voice",
    ".mp4" => "video",
    ".jpg" or ".jpeg" or ".png" => "image",
    _ => "file",              // 其他扩展名（包括 .mp3）当普通文件发，成员点开下载
};
Console.WriteLine($"{fileName} → type={type}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，地址上的 type 用上面选出来的值
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type={type}", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 请求体里字段名要跟着 type 变（"video"、"voice"……），匿名对象写不出来，改用 JsonObject
var part = new JsonObject { ["media_id"] = mediaId };
if (type == "video") part["title"] = Path.GetFileNameWithoutExtension(fileName);   // 只有视频有标题
var body = new JsonObject
{
    ["chatid"] = "proj2026",
    ["msgtype"] = type,
    [type] = part,
};
Console.WriteLine(body.ToJsonString());

var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"已按 {type} 消息发到 proj2026");
```

模拟接口实测输出（三次运行）：

```
PS D:\wecom-chat\Ch27Demo> dotnet run -- product-demo.mp4
product-demo.mp4 → type=video
{"chatid":"proj2026","msgtype":"video","video":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","title":"product-demo"}}
已按 video 消息发到 proj2026

PS D:\wecom-chat\Ch27Demo> dotnet run -- notice.amr
notice.amr → type=voice
{"chatid":"proj2026","msgtype":"voice","voice":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
已按 voice 消息发到 proj2026

PS D:\wecom-chat\Ch27Demo> dotnet run -- notice.mp3
notice.mp3 → type=file
{"chatid":"proj2026","msgtype":"file","file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
已按 file 消息发到 proj2026
```

`notice.mp3` 被当成普通文件发出，群成员看到的是一个文件，要点开下载才能听。想让它变成语音条，就要先转成 AMR。这个程序只按扩展名判断，改了扩展名的文件仍然会被误判；要更稳妥，可以把第 2 步的文件头检查加到 `.amr` 分支里。
