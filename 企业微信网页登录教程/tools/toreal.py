import glob,re,json
UID='8f3c2a71-5d4e-4b9a-9c1e-2b7d6a0f4e13'
old4='''// 调企业微信用的三项配置，来自 appsettings.json 的 "WeCom" 节
// 开发时 ApiBase 指向模拟企业微信，上线时改成 https://qyapi.weixin.qq.com
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"]!;
string secret = builder.Configuration["WeCom:Secret"]!;

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
var http = new HttpClient();
'''
new4='''// 调企业微信用的配置，来自 "WeCom" 节
// ApiBase（接口地址）写在 appsettings.json 里；CorpId、Secret 是机密：
// 开发时放在"用户机密"里（不在项目文件夹中），上线时放在服务器上的 appsettings.Production.json
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"] ?? "";
string secret = builder.Configuration["WeCom:Secret"] ?? "";

// 机密没配置就不启动：启动时就报出原因，比运行到一半才看到 41002、41004 更容易发现
if (corpId == "" || secret == "")
{
    throw new InvalidOperationException(
        "没有配置 WeCom:CorpId 或 WeCom:Secret。开发时填在用户机密里，上线时填在 appsettings.Production.json 里");
}

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
// 超时设 10 秒：默认是 100 秒，企业微信连不上时页面会一直停在"正在识别身份…"
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
'''
old7='''// 调企业微信用的配置，来自 appsettings.json 的 "WeCom" 节
// 开发时两个 Base 都指向模拟企业微信；上线时 ApiBase 改成 https://qyapi.weixin.qq.com，
// AuthorizeBase 改成 https://open.weixin.qq.com（第 9 章）
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string authorizeBase = builder.Configuration["WeCom:AuthorizeBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"]!;
string agentId = builder.Configuration["WeCom:AgentId"]!;
string secret = builder.Configuration["WeCom:Secret"]!;
string redirectUri = builder.Configuration["WeCom:RedirectUri"]!;

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
var http = new HttpClient();
'''
new7='''// 调企业微信用的配置，来自 "WeCom" 节
// ApiBase、AuthorizeBase（两个地址）写在 appsettings.json 里；CorpId、AgentId、Secret、RedirectUri：
// 开发时放在"用户机密"里（不在项目文件夹中），上线时放在服务器上的 appsettings.Production.json
string apiBase = builder.Configuration["WeCom:ApiBase"]!;
string authorizeBase = builder.Configuration["WeCom:AuthorizeBase"]!;
string corpId = builder.Configuration["WeCom:CorpId"] ?? "";
string agentId = builder.Configuration["WeCom:AgentId"] ?? "";
string secret = builder.Configuration["WeCom:Secret"] ?? "";
string redirectUri = builder.Configuration["WeCom:RedirectUri"] ?? "";

// 有一项没配置就不启动：启动时就报出原因，比员工打开页面时才出错更容易发现
if (corpId == "" || agentId == "" || secret == "" || redirectUri == "")
{
    throw new InvalidOperationException(
        "WeCom:CorpId、AgentId、Secret、RedirectUri 有没配置的。开发时填在用户机密里，上线时填在 appsettings.Production.json 里");
}

// 整个网站只建一个 HttpClient，所有请求共用（每次 new 一个会耗尽连接）
// 超时设 10 秒：默认是 100 秒，企业微信连不上时页面会一直停在"正在识别身份…"
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
'''
for f in glob.glob('ch0[4-8]/*/Program.cs')+glob.glob('ch0[4-8]/*/*/Program.cs'):
    s=open(f,encoding='utf-8').read()
    if old4 in s: s=s.replace(old4,new4)
    elif old7 in s: s=s.replace(old7,new7)
    else: print('没匹配',f)
    s=s.replace('第 8 章会改成只在开发环境开放','第 7 章会改成只在开发环境开放')
    open(f,'w',encoding='utf-8').write(s)
for f in glob.glob('ch0[3-8]/*/wwwroot/index.html')+glob.glob('ch0[3-8]/*/*/wwwroot/index.html'):
    s=open(f,encoding='utf-8').read().replace('// 第 8 章会换成"从企业微信拿 code"','// 第 7 章会换成"从企业微信拿 code"'); open(f,'w',encoding='utf-8').write(s)
for f in glob.glob('ch0[4-8]/WeComLogin/appsettings.json'):
    s=open(f,encoding='utf-8').read()
    s=re.sub(r'"ApiBase": "http://localhost:5090"','"ApiBase": "https://qyapi.weixin.qq.com"',s)
    s=s.replace('"AuthorizeBase": "http://localhost:5090"','"AuthorizeBase": "https://open.weixin.qq.com"')
    s=re.sub(r',\n    "CorpId": "[^"]*"','',s); s=re.sub(r',\n    "AgentId": "[^"]*"','',s)
    s=re.sub(r',\n    "Secret": "[^"]*"','',s); s=re.sub(r',\n    "RedirectUri": "[^"]*"','',s)
    open(f,'w',encoding='utf-8').write(s)
for f in glob.glob('ch0[4-8]/WeComLogin/WeComLogin.csproj'):
    s=open(f,encoding='utf-8').read()
    if 'UserSecretsId' not in s:
        s=s.replace('    <ImplicitUsings>enable</ImplicitUsings>\n','    <ImplicitUsings>enable</ImplicitUsings>\n    <!-- 用户机密的编号：开发时 CorpId、Secret 存在本机的用户机密里，不放进项目（第 4 章） -->\n    <UserSecretsId>'+UID+'</UserSecretsId>\n')
    open(f,'w',encoding='utf-8').write(s)
