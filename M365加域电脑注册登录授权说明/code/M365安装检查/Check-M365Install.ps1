<#
.SYNOPSIS
  世纪互联版 Microsoft 365 E3：安装 Microsoft 365 企业应用版（Office）前的一键检查。

.DESCRIPTION
  只读检查，不修改电脑上的任何设置。检查以下内容，并给出「能不能装」的结论、原因和解决办法：
    1. Windows 版本    2. C 盘可用空间    3. 有没有管理员权限
    4. 已安装的 Office（批量版冲突、32/64 位冲突）
    5. 电脑和账号状态（dsregcmd /status：混合加入、双重状态、租户、PRT）
    6. 网络（Office 下载、激活、登录、设备注册地址）
    7. 许可证（可选，加 -CheckLicense，用 Microsoft Graph 查询自己账号的许可证）
  结果显示在窗口里，并保存到桌面的「M365安装检查报告.txt」。

.PARAMETER Bitness
  准备安装的位数，x64（默认）或 x86。

.PARAMETER CheckLicense
  自动查询许可证。需要已安装 Microsoft.Graph.Authentication 模块，会弹出登录窗口。

.PARAMETER NoNetwork
  跳过网络检查。

.PARAMETER DsregFile
  不运行 dsregcmd，改为分析保存好的 dsregcmd /status 输出文件（IT 分析员工发来的 dsreg.txt 时用）。

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -CheckLicense
#>
[CmdletBinding()]
param(
    [ValidateSet('x64', 'x86')][string]$Bitness = 'x64',
    [switch]$CheckLicense,
    [switch]$NoNetwork,
    [string]$DsregFile,
    [string]$ReportPath
)

$ErrorActionPreference = 'Continue'
$ScriptVersion = '1.0'
$IsWin = [Environment]::OSVersion.Platform -eq 'Win32NT'
$Chapter = '（详见说明文档{0}）'

# ---------------------------------------------------------------- 结果收集
$Results = New-Object System.Collections.Generic.List[object]

function Add-Result {
    param(
        [string]$Name,
        [ValidateSet('通过', '警告', '不通过', '跳过')][string]$Level,
        [string]$Detail,
        [string]$Reason = '',
        [string[]]$Fix = @(),
        [string]$Ref = ''
    )
    $Results.Add([pscustomobject]@{
        Name = $Name; Level = $Level; Detail = $Detail; Reason = $Reason; Fix = $Fix; Ref = $Ref
    })
}

# ---------------------------------------------------------------- 1. Windows 版本
function Test-OSVersion {
    if (-not $IsWin) { Add-Result 'Windows 版本' '跳过' '不是 Windows，无法检查'; return }
    try {
        $os = Get-CimInstance Win32_OperatingSystem -ErrorAction Stop
        $build = [int]$os.BuildNumber
        $is64 = [Environment]::Is64BitOperatingSystem
        $text = '{0}（版本号 {1}，{2}）' -f $os.Caption, $os.BuildNumber, $(if ($is64) { '64 位' } else { '32 位' })
        if ($build -ge 22000) {
            Add-Result 'Windows 版本' '通过' $text
        } elseif ($build -ge 19044) {
            Add-Result 'Windows 版本' '警告' $text `
                -Reason 'Windows 10 已结束常规支持，Office 在 Windows 10 上只在有限期限内提供安全更新。' `
                -Fix @('可以安装，但建议请 IT 安排升级到 Windows 11。')
        } else {
            Add-Result 'Windows 版本' '不通过' $text `
                -Reason '系统版本太旧，不在 Microsoft 365 企业应用版支持的范围内。' `
                -Fix @('请 IT 把系统升级到 Windows 11（或受支持的 Windows 10 22H2）。')
        }
        if (-not $is64 -and $Bitness -eq 'x64') {
            Add-Result '系统位数' '不通过' '32 位 Windows 不能安装 64 位 Office' `
                -Fix @('改装 32 位 Office（运行脚本时加 -Bitness x86），或请 IT 换装 64 位系统。')
        }
    } catch {
        Add-Result 'Windows 版本' '跳过' ('读取系统信息失败：' + $_.Exception.Message)
    }
}

# ---------------------------------------------------------------- 2. 磁盘空间
function Test-DiskSpace {
    $drive = if ($IsWin) { $env:SystemDrive } else { '/' }
    try {
        $d = New-Object System.IO.DriveInfo($drive)
        $gb = [math]::Round($d.AvailableFreeSpace / 1GB, 1)
        if ($gb -ge 4) {
            Add-Result '系统盘可用空间' '通过' ('{0} 可用 {1} GB' -f $drive, $gb)
        } else {
            Add-Result '系统盘可用空间' '不通过' ('{0} 只剩 {1} GB' -f $drive, $gb) `
                -Reason 'Office 安装至少需要 4 GB 可用空间。' `
                -Fix @('清理 C 盘：「设置」→「系统」→「存储」→「临时文件」，删除不需要的文件；或请 IT 协助。')
        }
    } catch {
        Add-Result '系统盘可用空间' '跳过' ('读取磁盘信息失败：' + $_.Exception.Message)
    }
}

# ---------------------------------------------------------------- 3. 管理员权限
function Test-AdminRight {
    if (-not $IsWin) { Add-Result '管理员权限' '跳过' '不是 Windows，无法检查'; return }
    try {
        # 用 SID 判断（不受系统语言影响）：S-1-5-32-544 = 本地 Administrators 组
        # whoami /groups 的列名随系统语言变化，所以直接在输出里找 SID
        $isAdminMember = [bool]((whoami /groups) -match 'S-1-5-32-544')
        if ($isAdminMember) {
            Add-Result '管理员权限' '通过' '当前账号在本机管理员组里，安装时点「是」即可'
        } else {
            Add-Result '管理员权限' '不通过' '当前账号不是本机管理员' `
                -Reason '安装 Office 需要本机管理员权限。' `
                -Fix @('请 IT 远程安装，或由 IT 通过 Intune / SCCM 统一推送 Office。',
                       '如果公司规定由 IT 统一推送，这一项不通过是正常的。') `
                -Ref ($Chapter -f '第 16 章')
        }
    } catch {
        Add-Result '管理员权限' '跳过' ('检查失败：' + $_.Exception.Message)
    }
}

# ---------------------------------------------------------------- 4. 已安装的 Office
function Get-UninstallEntries {
    $paths = @(
        @{ Path = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'; Bits = '64 位' },
        @{ Path = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'; Bits = '32 位' }
    )
    foreach ($p in $paths) {
        Get-ItemProperty $p.Path -ErrorAction SilentlyContinue |
            Where-Object { $_.DisplayName } |
            ForEach-Object { $_ | Add-Member -NotePropertyName Bits -NotePropertyValue $p.Bits -PassThru -Force }
    }
}

function Test-ExistingOffice {
    if (-not $IsWin) { Add-Result '已安装的 Office' '跳过' '不是 Windows，无法检查'; return }

    $c2r = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Office\ClickToRun\Configuration' -ErrorAction SilentlyContinue
    if ($c2r -and $c2r.ProductReleaseIds) {
        $plat = if ($c2r.Platform -eq 'x86') { 'x86' } else { 'x64' }
        $text = '已安装即点即用版：{0}，版本 {1}，{2} 位' -f $c2r.ProductReleaseIds, $c2r.VersionToReport, $(if ($plat -eq 'x64') { '64' } else { '32' })
        if ($plat -ne $Bitness) {
            Add-Result '已安装的 Office' '不通过' $text `
                -Reason ('电脑上已有 {0} 位的 Office 组件，不能再装 {1} 位的。' -f $(if ($plat -eq 'x64') { '64' } else { '32' }), $(if ($Bitness -eq 'x64') { '64' } else { '32' })) `
                -Fix @('和 IT 确认公司统一的位数。', ('如果已装的就是公司要求的版本，运行脚本时加 -Bitness {0} 重新检查。' -f $plat)) `
                -Ref ($Chapter -f '第 9 章「常见问题：同时装了 32 位和 64 位」')
        } else {
            Add-Result '已安装的 Office' '通过' ($text + '。已经装好了，一般不需要再装，打开 Word →「文件」→「帐户」确认是否已激活') `
                -Ref ($Chapter -f '第 9 章 9.7 节')
        }
        $script:OfficeInstalled = $true
    }

    # 批量版（MSI）Office：2010/2013/2016/2019 批量许可版，和即点即用版不能共存
    $msi = Get-UninstallEntries | Where-Object {
        $_.WindowsInstaller -eq 1 -and -not $_.SystemComponent -and
        $_.DisplayName -match '^Microsoft (Office|Visio|Project)' -and
        $_.DisplayName -notmatch 'Proof|MUI|Shared|Click-to-Run|Language|校对|共享|语言'
    }
    if ($msi) {
        $names = ($msi | ForEach-Object { '{0}（{1}）' -f $_.DisplayName, $_.Bits } | Sort-Object -Unique) -join '；'
        Add-Result '旧的批量版 Office' '不通过' $names `
            -Reason '电脑上有 Windows Installer（MSI）方式安装的旧 Office，和 Microsoft 365 企业应用版冲突。' `
            -Fix @('请 IT 先卸载这些旧版本（「设置」→「应用」→「安装的应用」，或用 IT 的卸载工具），再安装。') `
            -Ref ($Chapter -f '第 9 章 9.3 节第 ④ 项')
    } elseif (-not $script:OfficeInstalled) {
        Add-Result '已安装的 Office' '通过' '没有发现已安装的 Office，也没有冲突的旧版本'
    }
}

# ---------------------------------------------------------------- 5. dsregcmd
function Get-DsregText {
    if ($DsregFile) {
        if (-not (Test-Path $DsregFile)) { return $null }
        return Get-Content -LiteralPath $DsregFile -Raw
    }
    if (-not $IsWin) { return $null }
    return (& dsregcmd.exe /status 2>&1 | Out-String)
}

function ConvertFrom-Dsreg {
    param([string]$Text)
    $map = @{}
    foreach ($line in ($Text -split "`r?`n")) {
        # 形如「             AzureAdJoined : YES」；值里可能有 URL 的冒号，所以要求键后面先有空格再有冒号
        if ($line -match '^\s*([A-Za-z][A-Za-z0-9 ]*?)\s+:\s?(.*)$') {
            $k = $Matches[1].Trim(); $v = $Matches[2].Trim()
            if (-not $map.ContainsKey($k)) { $map[$k] = $v }
        }
    }
    return $map
}

function Test-DeviceState {
    $text = Get-DsregText
    if (-not $text) {
        Add-Result '电脑和账号状态' '跳过' $(if ($DsregFile) { "找不到文件 $DsregFile" } else { '无法运行 dsregcmd /status' })
        return
    }
    $s = ConvertFrom-Dsreg $text
    $script:Dsreg = $s

    if ($IsWin -and -not $DsregFile) {
        $p = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
        if ($p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
            Add-Result '运行方式' '警告' '脚本是以管理员身份运行的' `
                -Reason 'dsregcmd 以管理员身份运行时，看到的用户状态和 PRT 状态可能不准。' `
                -Fix @('关掉窗口，直接双击「双击运行检查.cmd」（不要选「以管理员身份运行」）重新检查。')
        }
    }

    # 5a 混合加入
    $aad = $s['AzureAdJoined']; $dom = $s['DomainJoined']
    if ($aad -eq 'YES' -and $dom -eq 'YES') {
        Add-Result '设备混合加入' '通过' ('AzureAdJoined : YES，DomainJoined : YES（域 {0}）' -f $s['DomainName'])
    } elseif ($dom -eq 'YES') {
        Add-Result '设备混合加入' '警告' 'DomainJoined : YES，但 AzureAdJoined : NO' `
            -Reason '电脑在公司域里，但还没有完成混合加入。Office 可以安装，但打开时不能自动登录、激活时要手动输入账号。' `
            -Fix @('在公司内网（或连 VPN）重启电脑并用域账号登录，等 1 小时后重新检查。',
                   '刚执行过 dsregcmd /leave 时要等同步完成。',
                   '仍然是 NO，把桌面上的检查报告发给 IT。') `
            -Ref ($Chapter -f '第 14 章')
    } elseif ($aad -eq 'YES') {
        Add-Result '设备混合加入' '通过' 'AzureAdJoined : YES（Entra 加入，不在本地域）'
    } else {
        Add-Result '设备混合加入' '警告' ('AzureAdJoined : {0}，DomainJoined : {1}' -f $aad, $dom) `
            -Reason '这台电脑没有加入公司域，也没有加入 Entra ID，不是标准的公司电脑。' `
            -Fix @('如果这是公司电脑，请 IT 按公司流程加域。') `
            -Ref ($Chapter -f '第 3 章 3.1 节')
    }

    # 5b 双重状态
    $wp = $s['WorkplaceJoined']
    if ($wp -eq 'YES' -and $dom -eq 'YES') {
        Add-Result '双重状态' '警告' 'WorkplaceJoined : YES' `
            -Reason '加域电脑又被「Entra 注册」了一次（多出一条 registered 记录），可能导致 Office、Teams 反复要求登录。' `
            -Fix @('「设置」→「帐户」→「访问工作或学校帐户」，断开单独的工作帐户（不要断开「已连接到 … AD 域」）。',
                   '按 IT 的要求用管理员命令提示符运行 dsregcmd /leave，重启后等待重新加入。',
                   '请 IT 在后台删除多余的「已注册」记录。') `
            -Ref ($Chapter -f '第 11 章')
    } elseif ($wp) {
        Add-Result '双重状态' '通过' ('WorkplaceJoined : {0}' -f $wp)
    }

    # 5c 租户
    $tn = $s['TenantName']; $auth = $s['AuthCodeUrl']; if (-not $auth) { $auth = $s['AzureAdPrtAuthority'] }
    if ($tn -or $auth) {
        if ($auth -match 'partner\.microsoftonline\.cn') {
            Add-Result '注册的租户' '通过' ('TenantName : {0}（世纪互联版）' -f $tn)
        } elseif ($auth -match 'microsoftonline\.com') {
            Add-Result '注册的租户' '不通过' ('TenantName : {0}，地址是国际版 {1}' -f $tn, $auth) `
                -Reason '电脑注册到了国际版或别的公司租户，Office 会登录到错误的地方。' `
                -Fix @('断开别的公司工作帐户；请 IT 检查 SCP；用 dsregcmd /leave 清除后在公司内网重新加入。') `
                -Ref ($Chapter -f '第 19 章')
        } else {
            Add-Result '注册的租户' '警告' ('TenantName : {0}' -f $tn) -Fix @('请确认这是你们公司的名称。') -Ref ($Chapter -f '第 19 章')
        }
    }

    # 5d PRT
    $prt = $s['AzureAdPrt']
    if ($prt -eq 'YES') {
        Add-Result '登录凭据 PRT' '通过' ('AzureAdPrt : YES，上次更新 {0}' -f $s['AzureAdPrtUpdateTime'])
    } elseif ($prt -eq 'NO') {
        $err = $s['Server Error Description']
        $fix = @('确认已联网，注销 Windows 后用域账号密码重新登录，再检查一次。')
        if ($err -match 'AADSTS50126') { $fix = @('密码不对或刚改过密码：等 5 分钟，注销后用新密码重新登录。') }
        elseif ($err -match 'AADSTS50034') { $fix = @('云端找不到账号：请 IT 检查账号同步和登录名后缀。') }
        elseif ($err -match 'AADSTS50057|AADSTS50053') { $fix = @('账号被禁用或锁定：请联系 IT。') }
        elseif ($s['HTTP Error'] -and $s['HTTP Error'] -ne '0x0') { $fix = @('网络连不上登录地址：检查网络、VPN，公司有代理时请 IT 检查。') }
        Add-Result '登录凭据 PRT' '警告' ('AzureAdPrt : NO' + $(if ($err) { '；' + $err } else { '' })) `
            -Reason '没有 PRT，Office 打开后不能自动登录和激活，需要手动输入账号。安装本身不受影响。' `
            -Fix $fix -Ref ($Chapter -f '第 13 章')
    }
}

# ---------------------------------------------------------------- 6. 网络
function Test-Url {
    param([string]$Url, [int]$TimeoutMs = 10000)
    try {
        $req = [System.Net.WebRequest]::Create($Url)
        $req.Method = 'HEAD'
        $req.Timeout = $TimeoutMs
        $req.Proxy = [System.Net.WebRequest]::DefaultWebProxy        # 走系统（Internet 选项）里的代理
        if ($req.Proxy) { $req.Proxy.Credentials = [System.Net.CredentialCache]::DefaultCredentials }
        $resp = $req.GetResponse(); $code = [int]$resp.StatusCode; $resp.Close()
        return @{ Ok = $true; Info = "HTTP $code" }
    } catch [System.Net.WebException] {
        if ($_.Exception.Response) {                                  # 服务器有回应（如 403/404），说明网络是通的
            $code = [int]$_.Exception.Response.StatusCode
            return @{ Ok = $true; Info = "HTTP $code（有回应，网络是通的）" }
        }
        if (Test-TrustFailure $_.Exception) { return @{ Ok = $false; Trust = $true; Info = $_.Exception.Message } }
        return @{ Ok = $false; Info = $_.Exception.Message }
    } catch {
        if (Test-TrustFailure $_.Exception) { return @{ Ok = $false; Trust = $true; Info = $_.Exception.Message } }
        return @{ Ok = $false; Info = $_.Exception.Message }
    }
}

function Test-TrustFailure {
    # 证书校验失败：TCP 和 TLS 握手已经到达对方，只是证书不被信任
    param($Ex)
    while ($Ex) {
        if ($Ex -is [System.Net.WebException] -and $Ex.Status -eq [System.Net.WebExceptionStatus]::TrustFailure) { return $true }
        if ($Ex -is [System.Security.Authentication.AuthenticationException]) { return $true }
        $Ex = $Ex.InnerException
    }
    return $false
}

function Test-Network {
    if ($NoNetwork) { Add-Result '网络' '跳过' '按要求跳过了网络检查'; return }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $targets = @(
        @{ Url = 'https://officecdn.microsoft.com';                          Use = '下载 Office 安装文件'; Must = $true },
        @{ Url = 'https://officeclient.microsoft.com';                       Use = 'Office 配置和激活';     Must = $true },
        @{ Url = 'https://activation.sls.microsoft.com';                     Use = '激活';                 Must = $true },
        @{ Url = 'https://login.partner.microsoftonline.cn';                 Use = '世纪互联版登录';       Must = $true },
        @{ Url = 'https://portal.partner.microsoftonline.cn';                Use = '门户（下载安装程序）'; Must = $true },
        @{ Url = 'https://enterpriseregistration.partner.microsoftonline.cn'; Use = '设备注册';             Must = $false }
    )
    foreach ($t in $targets) {
        $r = Test-Url $t.Url
        $name = '网络：' + ($t.Url -replace '^https://', '')
        if ($r.Ok) {
            Add-Result $name '通过' ('{0}，{1}' -f $t.Use, $r.Info)
        } elseif ($r.Trust) {
            Add-Result $name '警告' ('{0}，能连上，但证书校验失败' -f $t.Use) `
                -Reason '常见原因是公司代理在做 SSL 检查（替换了证书），或电脑缺少微软根证书。Office 下载、激活、设备注册可能因此失败。' `
                -Fix @('把检查报告发给 IT，请 IT 把这个地址排除在代理的 SSL 检查之外，并确认 Windows 根证书已更新。') `
                -Ref ($Chapter -f '第 4 章 4.4 节')
        } else {
            $lvl = if ($t.Must) { '不通过' } else { '警告' }
            Add-Result $name $lvl ('{0}，连不上：{1}' -f $t.Use, $r.Info) `
                -Reason $(if ($t.Must) { '这个地址连不上，Office 会下载失败或激活失败。' } else { '这个地址连不上，混合加入可能失败。' }) `
                -Fix @('确认电脑能上网；在公司外面时先连 VPN。',
                       '把检查报告发给 IT，请 IT 在防火墙和代理上放行这个地址（地址清单见说明文档附录 B）。') `
                -Ref ($Chapter -f '第 4 章')
        }
    }
    if ($IsWin) {
        $wh = (netsh winhttp show proxy 2>&1 | Out-String).Trim() -replace '\s+', ' '
        $script:WinHttpProxy = $wh
    }
}

# ---------------------------------------------------------------- 7. 许可证（可选）
function Test-License {
    $manual = @('打开 https://portal.partner.microsoftonline.cn → 右上角头像 →「查看帐户」→「订阅」，看有没有「Microsoft 365 企业应用版」。',
                '没有的话请 IT 在管理中心给你分配 E3，并确认「Microsoft 365 企业应用版」已打开。',
                '想让脚本自动查：运行时加 -CheckLicense（需要 Microsoft.Graph.Authentication 模块）。')
    if (-not $CheckLicense) {
        Add-Result '许可证' '跳过' '没有自动检查（运行时加 -CheckLicense 可以自动查）' `
            -Reason '能不能激活 Office 取决于账号的许可证，脚本默认不登录你的账号，所以没有查。' `
            -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
        return
    }
    if (-not (Get-Module -ListAvailable Microsoft.Graph.Authentication)) {
        Add-Result '许可证' '跳过' '电脑上没有 Microsoft.Graph.Authentication 模块，无法自动查' -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
        return
    }
    try {
        Import-Module Microsoft.Graph.Authentication -ErrorAction Stop
        Connect-MgGraph -Environment China -Scopes 'User.Read' -NoWelcome -ErrorAction Stop | Out-Null
        $resp = Invoke-MgGraphRequest -Method GET -Uri 'v1.0/me/licenseDetails' -ErrorAction Stop
        $plans = @($resp.value | ForEach-Object { $_.servicePlans })
        $sku = (@($resp.value | ForEach-Object { $_.skuPartNumber }) -join '、')
        $office = $plans | Where-Object { $_.servicePlanName -eq 'OFFICESUBSCRIPTION' }
        if ($office -and @($office | Where-Object { $_.provisioningStatus -eq 'Success' }).Count -gt 0) {
            Add-Result '许可证' '通过' ('已分配：{0}；Microsoft 365 企业应用版：已启用' -f $sku)
        } elseif ($office) {
            Add-Result '许可证' '不通过' ('已分配：{0}；但 Microsoft 365 企业应用版状态是 {1}' -f $sku, (($office | ForEach-Object { $_.provisioningStatus }) -join '、')) `
                -Reason 'E3 已分配，但其中的「Microsoft 365 企业应用版」被关掉了，激活不了。' `
                -Fix @('请 IT 在管理中心 → 用户 → 你的账号 →「许可证和应用」→ 展开「应用」，勾选「Microsoft 365 企业应用版」。') `
                -Ref ($Chapter -f '第 15 章')
        } else {
            Add-Result '许可证' '不通过' $(if ($sku) { "已分配：$sku；其中没有 Microsoft 365 企业应用版" } else { '账号没有分配任何许可证' }) `
                -Reason '没有 Microsoft 365 企业应用版的许可证，装上也激活不了。' `
                -Fix @('请 IT 分配 Microsoft 365 E3 或 Office 365 E3，并确认「Microsoft 365 企业应用版」已打开。') `
                -Ref ($Chapter -f '第 15 章')
        }
        Disconnect-MgGraph -ErrorAction SilentlyContinue | Out-Null
    } catch {
        Add-Result '许可证' '跳过' ('自动查询失败：' + $_.Exception.Message) `
            -Reason '可能是公司不允许用户给 Graph PowerShell 授权，或者网络不通。' -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
    }
}

# ---------------------------------------------------------------- 输出
function Get-Verdict {
    $fail = @($Results | Where-Object Level -eq '不通过')
    $warn = @($Results | Where-Object Level -eq '警告')
    if ($fail.Count -gt 0) { return @{ Text = '暂时不能安装：有 {0} 项不通过，请先按下面的办法处理。' -f $fail.Count; Color = 'Red' } }
    if ($warn.Count -gt 0) { return @{ Text = '可以安装，但有 {0} 项需要注意：不处理的话，Office 可能不能自动登录或激活。' -f $warn.Count; Color = 'Yellow' } }
    return @{ Text = '可以安装。'; Color = 'Green' }
}

function Write-Report {
    $mark = @{ '通过' = '[√]'; '警告' = '[!]'; '不通过' = '[×]'; '跳过' = '[-]' }
    $color = @{ '通过' = 'Green'; '警告' = 'Yellow'; '不通过' = 'Red'; '跳过' = 'Gray' }
    $lines = New-Object System.Collections.Generic.List[string]
    $user = if ($IsWin) { (whoami /upn 2>$null) } else { $env:USER }
    $head = @(
        '====================================================================',
        '  Microsoft 365 企业应用版（Office）安装前检查　世纪互联版 E3',
        '====================================================================',
        ('  时间：{0}　电脑：{1}　账号：{2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm'), $env:COMPUTERNAME, $user),
        ('  准备安装：{0} 位　脚本版本：{1}' -f $(if ($Bitness -eq 'x64') { '64' } else { '32' }), $ScriptVersion),
        ''
    )
    foreach ($h in $head) { Write-Host $h -ForegroundColor Cyan; $lines.Add($h) }

    foreach ($r in $Results) {
        $l = '{0} {1}：{2}' -f $mark[$r.Level], $r.Name, $r.Detail
        Write-Host $l -ForegroundColor $color[$r.Level]; $lines.Add($l)
    }

    $todo = @($Results | Where-Object { $_.Level -in @('不通过', '警告', '跳过') -and ($_.Reason -or $_.Fix.Count) })
    if ($todo.Count) {
        $t = ''; $lines.Add($t); Write-Host $t
        $t = '-------------------- 原因和解决办法 --------------------'
        Write-Host $t -ForegroundColor Cyan; $lines.Add($t)
        $i = 0
        foreach ($r in $todo) {
            $i++
            $l = '{0}. {1} {2}' -f $i, $mark[$r.Level], $r.Name
            Write-Host ''; Write-Host $l -ForegroundColor $color[$r.Level]; $lines.Add(''); $lines.Add($l)
            if ($r.Reason) { $l = '   原因：' + $r.Reason; Write-Host $l; $lines.Add($l) }
            if ($r.Fix.Count) {
                $l = '   办法：'; Write-Host $l; $lines.Add($l)
                $j = 0
                foreach ($f in $r.Fix) { $j++; $l = '     ({0}) {1}' -f $j, $f; Write-Host $l; $lines.Add($l) }
            }
            if ($r.Ref) { $l = '   ' + $r.Ref; Write-Host $l -ForegroundColor DarkGray; $lines.Add($l) }
        }
    }

    $v = Get-Verdict
    $sep = '===================================================================='
    Write-Host ''; Write-Host $sep -ForegroundColor Cyan
    Write-Host ('  结论：' + $v.Text) -ForegroundColor $v.Color
    if (@($Results | Where-Object { $_.Name -eq '许可证' -and $_.Level -eq '跳过' }).Count) {
        Write-Host '  注意：许可证没有自动检查，请按上面「许可证」一项的办法在门户里确认。' -ForegroundColor Yellow
    }
    Write-Host $sep -ForegroundColor Cyan
    $lines.Add(''); $lines.Add($sep); $lines.Add('  结论：' + $v.Text)
    if ($script:WinHttpProxy) { $lines.Add('  WinHTTP 代理：' + $script:WinHttpProxy) }
    $lines.Add($sep)

    if ($script:Dsreg -and -not $DsregFile -and $IsWin) {
        $lines.Add(''); $lines.Add('-------------------- dsregcmd /status 原始输出（给 IT 看）--------------------')
        $lines.Add((Get-DsregText))
    }

    if (-not $ReportPath) {
        $desk = [Environment]::GetFolderPath('Desktop'); if (-not $desk) { $desk = (Get-Location).Path }
        $ReportPath = Join-Path $desk 'M365安装检查报告.txt'
    }
    try {
        [System.IO.File]::WriteAllText($ReportPath, ($lines -join "`r`n"), (New-Object System.Text.UTF8Encoding($true)))
        Write-Host ''; Write-Host ('报告已保存：' + $ReportPath) -ForegroundColor Cyan
        Write-Host '需要 IT 帮忙时，把这个文件发给 IT（里面有电脑和账号信息，不要发到外部群里）。'
    } catch {
        Write-Host ('报告保存失败：' + $_.Exception.Message) -ForegroundColor Red
    }
}

# ---------------------------------------------------------------- 主流程
Write-Host '正在检查，大约需要 30 秒到 1 分钟，请稍候……' -ForegroundColor Cyan
$script:OfficeInstalled = $false
Test-OSVersion
Test-DiskSpace
Test-AdminRight
Test-ExistingOffice
Test-DeviceState
Test-Network
Test-License
Write-Host ''
Write-Report
