<#
.SYNOPSIS
  世纪互联版 Microsoft 365 E3：安装 Microsoft 365 企业应用版（Office）前的一键检查。

.DESCRIPTION
  只读检查，不修改电脑上的任何设置。检查以下内容，并给出「能不能装」的结论、原因和解决办法：
    1. Windows 版本        2. C 盘可用空间        3. 有没有管理员权限
    4. 已安装的 Office（消费者版、批量版、MSI 版、商店版、32/64 位冲突）
    5. 登录 Windows 的账户（域账号还是本机账户）
    6. 电脑和账号状态（dsregcmd /status：混合加入、双重状态、租户、PRT）
    7. 网络（Office 下载、激活、登录、设备注册地址）
    8. 许可证（可选，加 -CheckLicense -ClientId -TenantId，用 Microsoft Graph 查询自己账号的许可证）
  结果显示在窗口里，并保存到用户目录下的「M365安装检查报告.txt」。

.PARAMETER Bitness
  准备安装的位数，x64（默认）或 x86。

.PARAMETER CheckLicense
  自动查询许可证。需要 Microsoft.Graph.Authentication 模块，以及 IT 提供的应用 ID 和租户 ID。

.PARAMETER ClientId
  IT 在世纪互联版 Entra 里注册的应用的应用程序(客户端) ID（说明文档附录 D 的 D.1 节）。

.PARAMETER TenantId
  世纪互联版租户 ID。

.PARAMETER NoNetwork
  跳过网络检查。

.PARAMETER OfflineInstall
  准备用 Office 部署工具离线安装（说明文档第 23 章）：Office 下载地址和门户连不上只给警告；登录和激活地址仍然必须能连上。

.PARAMETER NoBrowser
  检查完以后不自动用 Edge 打开门户（默认会打开，方便员工确认许可证和网页自动登录）。

.PARAMETER DsregFile
  只分析保存好的 dsregcmd /status 输出文件（IT 分析员工发来的 dsreg.txt 时用），不检查本机的其他项目。

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -CheckLicense -ClientId <应用ID> -TenantId <租户ID>
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Check-M365Install.ps1 -OfflineInstall
#>
[CmdletBinding()]
param(
    [ValidateSet('x64', 'x86')][string]$Bitness = 'x64',
    [switch]$CheckLicense,
    [string]$ClientId,
    [string]$TenantId,
    [switch]$NoNetwork,
    [switch]$OfflineInstall,
    [switch]$NoBrowser,
    [string]$DsregFile,
    [string]$ReportPath
)

# 公司用 AppLocker / WDAC 限制 PowerShell 时，脚本里的 .NET 调用会失败，直接说明并退出
if ($ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage') {
    Write-Host '公司策略限制了 PowerShell（受限语言模式），这个检查脚本不能运行。请把这个提示截图发给 IT，由 IT 检查。' -ForegroundColor Red
    exit 1
}

$ErrorActionPreference = 'Continue'
$ScriptVersion = '1.7'
$IsWin = [Environment]::OSVersion.Platform -eq 'Win32NT'
$Chapter = '（详见说明文档{0}）'
$FileOnly = [bool]$DsregFile
$script:OfficeInstalled = $false
$script:IsLocalAccount = $false
$script:DsregText = $null
$script:WinHttpProxy = $null

function Get-BitText { param([string]$b) if ($b -eq 'x86') { '32' } else { '64' } }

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
        if ($build -ge 26100) {
            Add-Result 'Windows 版本' '通过' $text
        } elseif ($build -ge 22000) {
            Add-Result 'Windows 版本' '警告' $text `
                -Reason '这是较早的 Windows 11 版本，可能已经停止服务。Office 可以安装，但建议先更新系统。' `
                -Fix @('「设置」→「Windows 更新」检查更新，或请 IT 升级到最新的 Windows 11 版本。')
        } elseif ($build -ge 19045) {
            Add-Result 'Windows 版本' '警告' $text `
                -Reason 'Windows 10 已结束常规支持，Office 在 Windows 10 上只在有限期限内提供安全更新。' `
                -Fix @('可以安装，但建议请 IT 安排升级到 Windows 11。')
        } else {
            Add-Result 'Windows 版本' '不通过' $text `
                -Reason '系统版本太旧，不在 Microsoft 365 企业应用版支持的范围内。' `
                -Fix @('请 IT 把系统升级到 Windows 11。')
        }
        if (-not $is64 -and $Bitness -eq 'x64') {
            Add-Result '系统位数' '不通过' '32 位 Windows 不能安装 64 位 Office' `
                -Fix @('改装 32 位 Office（运行脚本时加 -Bitness x86），或请 IT 换装 64 位系统。')
        }
        if ($is64 -and -not [Environment]::Is64BitProcess) {
            Add-Result '运行方式' '警告' '脚本是在 32 位 PowerShell 里运行的' `
                -Reason '32 位 PowerShell 读不到部分 64 位注册表，已装 Office 的检查可能不准。' `
                -Fix @('用文件夹里的「双击运行检查.cmd」启动，它会使用系统默认的 64 位 PowerShell。')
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
        # whoami /groups 的列名随系统语言变化，所以直接在输出里找 SID：S-1-5-32-544 = 本地 Administrators 组
        $isAdminMember = [bool]((whoami /groups) -match 'S-1-5-32-544')
        if ($isAdminMember) {
            Add-Result '管理员权限' '通过' '当前账号在本机管理员组里，安装时点「是」即可'
        } else {
            Add-Result '管理员权限' '警告' '当前账号不是本机管理员，不能自己安装' `
                -Reason '安装 Office 需要本机管理员权限。多数公司由 IT 统一推送或远程安装，这种情况是正常的。' `
                -Fix @('请 IT 远程安装，或等 IT 通过 Intune / SCCM 推送 Office。') `
                -Ref ($Chapter -f '第 16 章')
        }
    } catch {
        Add-Result '管理员权限' '跳过' ('检查失败：' + $_.Exception.Message)
    }
}

# ---------------------------------------------------------------- 4. 已安装的 Office
function Get-UninstallEntries {
    $views = @()
    if ([Environment]::Is64BitOperatingSystem) {
        $views += @{ Path = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'; Bits = '64 位' }
        $views += @{ Path = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'; Bits = '32 位' }
    } else {
        $views += @{ Path = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'; Bits = '32 位' }
    }
    foreach ($v in $views) {
        Get-ItemProperty $v.Path -ErrorAction SilentlyContinue |
            Where-Object { $_.DisplayName } |
            ForEach-Object { $_ | Add-Member -NotePropertyName Bits -NotePropertyValue $v.Bits -PassThru -Force }
    }
}

function Get-OfficeKind {
    # 按即点即用产品 ID 分类（产品 ID 见微软「Office 部署工具支持的即点即用产品 ID」）
    param([string]$Id)
    # Visio、Project 的批量版可以和企业应用版一起安装，单独归类
    if ($Id -match '^(Visio|Project)') { return 'VisioProject' }
    if ($Id -match '^O365ProPlus(EEANoTeams)?Retail$') { return 'Enterprise' }
    if ($Id -match '^O365Business(EEANoTeams)?Retail$') { return 'Business' }
    if ($Id -match 'LanguagePack|ProofingTools|AccessRuntime') { return 'Addon' }
    # 其余零售版（家庭版 Home2024Retail、家庭和学生版、个人版、专业版、单个应用的零售版等）都是消费者版或零售永久版
    if ($Id -match 'Retail$') { return 'Consumer' }
    # 其余批量版（ProPlus2021Volume、Standard2024Volume、单个应用的批量版等）
    if ($Id -match 'Volume$') { return 'Volume' }
    return 'Other'
}

function Test-ExistingOffice {
    if (-not $IsWin) { Add-Result '已安装的 Office' '跳过' '不是 Windows，无法检查'; return }
    $found = $false

    # 即点即用版
    $c2r = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Office\ClickToRun\Configuration' -ErrorAction SilentlyContinue
    if ($c2r -and $c2r.ProductReleaseIds) {
        $found = $true; $script:OfficeInstalled = $true
        $plat = if ($c2r.Platform -eq 'x86') { 'x86' } else { 'x64' }
        $ids = @($c2r.ProductReleaseIds -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        $kinds = @{}
        foreach ($id in $ids) { $kinds[$id] = Get-OfficeKind $id }
        $text = '已安装即点即用版：{0}，版本 {1}，{2} 位' -f ($ids -join '、'), $c2r.VersionToReport, (Get-BitText $plat)

        $consumer = @($ids | Where-Object { $kinds[$_] -eq 'Consumer' })
        $volume = @($ids | Where-Object { $kinds[$_] -eq 'Volume' })
        $business = @($ids | Where-Object { $kinds[$_] -eq 'Business' })
        $enterprise = @($ids | Where-Object { $kinds[$_] -eq 'Enterprise' })

        if ($consumer.Count) {
            Add-Result '已安装的 Office' '不通过' $text `
                -Reason ('{0} 是家庭版、个人版、家庭和学生版等消费者版或零售永久版，只能用个人 Microsoft 账号或产品密钥激活，公司的工作账号激活不了，也不能和企业应用版同时安装。' -f ($consumer -join '、')) `
                -Fix @('请 IT 先卸载这个版本（「设置」→「应用」→「安装的应用」），再安装 Microsoft 365 企业应用版。',
                       '不要在这个版本里点「购买」或「免费试用」。') `
                -Ref ($Chapter -f '第 9 章 9.3 节、第 15 章')
        } elseif ($volume.Count) {
            Add-Result '已安装的 Office' '不通过' $text `
                -Reason ('{0} 是 Office 2019/2021/2024 的批量版，和 Microsoft 365 企业应用版不能同时安装。' -f ($volume -join '、')) `
                -Fix @('请 IT 先卸载批量版，再安装 Microsoft 365 企业应用版。') `
                -Ref ($Chapter -f '第 9 章 9.3 节')
        } elseif ($plat -ne $Bitness) {
            Add-Result '已安装的 Office' '不通过' $text `
                -Reason ('电脑上已有 {0} 位的 Office 组件，不能再装 {1} 位的。' -f (Get-BitText $plat), (Get-BitText $Bitness)) `
                -Fix @('和 IT 确认公司统一的位数。', ('如果已装的就是公司要求的位数，运行脚本时加 -Bitness {0} 重新检查。' -f $plat)) `
                -Ref ($Chapter -f '第 9 章「常见问题：同时装了 32 位和 64 位」')
        } elseif ($enterprise.Count) {
            Add-Result '已安装的 Office' '通过' ($text + '。已经装好了企业应用版，一般不需要再装，打开 Word →「文件」→「帐户」确认是否已激活') `
                -Ref ($Chapter -f '第 9 章 9.7 节')
        } elseif ($business.Count) {
            Add-Result '已安装的 Office' '警告' $text `
                -Reason '装的是 Microsoft 365 商业应用版，不是 E3 通常对应的企业应用版，可能激活不了。' `
                -Fix @('请 IT 确认是否需要改装 Microsoft 365 企业应用版。') `
                -Ref ($Chapter -f '第 9 章')
        } else {
            Add-Result '已安装的 Office' '警告' ($text + '（只有 Visio、Project 或语言包等组件）') `
                -Reason '没有发现 Office 主程序，只有其他组件；新装的 Office 要和这些组件位数一致。' `
                -Ref ($Chapter -f '第 9 章 9.3 节')
        }
    }

    # MSI 版 Office 2007/2010/2013/2016：看「卸载」注册表里的 Office1x.* 条目和 Office 产品 GUID 条目（不依赖 SystemComponent）
    $msiNames = @()
    $exclude = 'Viewer|Web Components|Compatibility Pack|Access database engine|Runtime|Interop|Primary Interop|Proof|MUI|Language|Shared|Click-to-Run|校对|共享|语言'
    $msiNames += Get-UninstallEntries | Where-Object {
        ($_.PSChildName -match '^Office1[2456]\.' -or ($_.PSChildName -match '^\{9\d{4}0000-.+-0000000FF1CE\}$' -and $_.WindowsInstaller -eq 1)) -and
        $_.DisplayName -match '^Microsoft (Office|Visio|Project)' -and $_.DisplayName -notmatch $exclude
    } | ForEach-Object { '{0}（{1}）' -f $_.DisplayName, $_.Bits }
    $msiNames = @($msiNames | Sort-Object -Unique)
    if ($msiNames.Count) {
        $found = $true
        Add-Result '旧的 MSI 版 Office' '不通过' ($msiNames -join '；') `
            -Reason '电脑上有 Windows Installer（MSI）方式安装的旧 Office、Visio 或 Project（2007–2016），和 Microsoft 365 企业应用版冲突。' `
            -Fix @('先问清上面列出的哪些还要用（特别是 Visio、Project）。',
                   '请 IT 再决定怎样卸载：Office 部署工具的 RemoveMSI 会把列出的 MSI 产品连同语言包一起卸载，要保留的产品要另外写 IgnoreProduct。') `
            -Ref ($Chapter -f '第 23 章 23.5 节第 2 步')
    }

    # 商店版（部分电脑厂商预装的旧 Office）
    try {
        $appx = @(Get-AppxPackage -Name 'Microsoft.Office.Desktop*' -ErrorAction Stop)
        if ($appx.Count) {
            $found = $true
            Add-Result '商店版 Office' '不通过' (($appx | ForEach-Object { $_.Name }) -join '、') `
                -Reason '电脑上有应用商店方式安装的 Office（多为厂商预装），和 Microsoft 365 企业应用版冲突。' `
                -Fix @('请 IT 卸载后再安装企业应用版。') -Ref ($Chapter -f '第 9 章 9.3 节')
        }
    } catch { Write-Verbose "无法检查商店版 Office：$($_.Exception.Message)" }

    if (-not $found) {
        Add-Result '已安装的 Office' '通过' '没有发现已安装的 Office，也没有冲突的旧版本'
    }
}

# ---------------------------------------------------------------- 5. 登录 Windows 的账户
function Test-LogonAccount {
    if (-not $IsWin) { Add-Result '登录 Windows 的账户' '跳过' '不是 Windows，无法检查'; return }
    $who = (whoami 2>$null | Out-String).Trim()
    if ($env:USERDOMAIN -and $env:COMPUTERNAME -and ($env:USERDOMAIN -eq $env:COMPUTERNAME)) {
        $script:IsLocalAccount = $true
        Add-Result '登录 Windows 的账户' '不通过' ('当前是本机账户：{0}' -f $who) `
            -Reason '用本机账户登录 Windows 时拿不到 PRT，Office 不能自动激活；手动登录工作账号也可能被公司的条件访问拒绝（AADSTS53000、53001、53003）。' `
            -Fix @('注销 Windows，在登录界面点「其他用户」，用域账号（例如 SAMPLE\账号名）登录后再检查和安装。') `
            -Ref ($Chapter -f '第 22 章')
    } else {
        Add-Result '登录 Windows 的账户' '通过' ('域账号：{0}' -f $who)
    }
}

# ---------------------------------------------------------------- 6. dsregcmd
function Read-TextFile {
    # 先按 BOM 判断；没有 BOM 时先按 UTF-8 严格解码，失败再按系统默认编码（中文系统是 GBK）
    param([string]$Path)
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -ge 2 -and $bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) { return [System.Text.Encoding]::Unicode.GetString($bytes, 2, $bytes.Length - 2) }
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) { return [System.Text.Encoding]::UTF8.GetString($bytes, 3, $bytes.Length - 3) }
    try { return (New-Object System.Text.UTF8Encoding($false, $true)).GetString($bytes) }
    catch { return [System.Text.Encoding]::Default.GetString($bytes) }
}

function Get-DsregText {
    if ($DsregFile) {
        if (-not (Test-Path -LiteralPath $DsregFile)) { return $null }
        return Read-TextFile $DsregFile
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
    $script:DsregText = $text
    $s = ConvertFrom-Dsreg $text

    if ($IsWin -and -not $DsregFile) {
        $p = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
        if ($p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
            Add-Result '运行方式' '警告' '脚本是以管理员身份运行的' `
                -Reason 'dsregcmd 以管理员身份运行时，看到的用户状态和 PRT 状态可能不准。' `
                -Fix @('关掉窗口，直接双击「双击运行检查.cmd」（不要选「以管理员身份运行」）重新检查。')
        }
    }

    # 6a 混合加入
    $aad = $s['AzureAdJoined']; $dom = $s['DomainJoined']
    if ($aad -eq 'YES' -and $dom -eq 'YES') {
        Add-Result '设备混合加入' '通过' ('AzureAdJoined : YES，DomainJoined : YES（域 {0}）' -f $s['DomainName'])
    } elseif ($dom -eq 'YES') {
        Add-Result '设备混合加入' '警告' 'DomainJoined : YES，但 AzureAdJoined : NO' `
            -Reason '电脑在公司域里，但还没有完成混合加入。Office 打开时不能自动登录；公司有要求公司电脑的条件访问时，手动登录也会被拒，激活不了。' `
            -Fix @('在公司内网（或连 VPN）重启电脑并用域账号登录，等 1 小时后重新检查。',
                   '刚执行过 dsregcmd /leave 时要等同步完成。',
                   '仍然是 NO，把检查报告发给 IT。') `
            -Ref ($Chapter -f '第 14 章')
    } elseif ($aad -eq 'YES') {
        Add-Result '设备混合加入' '通过' 'AzureAdJoined : YES（Entra 加入，不在本地域）'
    } else {
        Add-Result '设备混合加入' '警告' ('AzureAdJoined : {0}，DomainJoined : {1}' -f $aad, $dom) `
            -Reason '这台电脑没有加入公司域，也没有加入 Entra ID，不是标准的公司电脑。' `
            -Fix @('如果这是公司电脑，请 IT 按公司流程加域。') `
            -Ref ($Chapter -f '第 3 章 3.1 节')
    }

    # 6b 双重状态 / 已注册
    $wp = $s['WorkplaceJoined']
    if ($wp -eq 'YES' -and $script:IsLocalAccount) {
        Add-Result '本机账户下的工作帐户' '警告' 'WorkplaceJoined : YES（当前本机账户添加了工作帐户）' `
            -Reason '本机账户下添加的工作帐户会产生一条「已注册」记录，Windows 不会自动清除。' `
            -Fix @('在本机账户下：「设置」→「帐户」→「访问工作或学校帐户」，断开单独的工作帐户（不要断开「已连接到 … AD 域」）。',
                   '不要为此运行 dsregcmd /leave（会让整台电脑退出混合加入）。改用域账号登录 Windows。',
                   '请 IT 删除云端多余的「已注册」记录。') `
            -Ref ($Chapter -f '第 22 章')
    } elseif ($wp -eq 'YES' -and $dom -eq 'YES') {
        Add-Result '双重状态' '警告' 'WorkplaceJoined : YES' `
            -Reason '加域电脑又被「Entra 注册」了一次（多出一条 registered 记录），可能导致 Office、Teams 反复要求登录。' `
            -Fix @('「设置」→「帐户」→「访问工作或学校帐户」，断开单独的工作帐户（不要断开「已连接到 … AD 域」）。',
                   '按 IT 的要求用管理员命令提示符运行 dsregcmd /leave，重启后等待重新加入。',
                   '请 IT 在后台删除多余的「已注册」记录。') `
            -Ref ($Chapter -f '第 11 章')
        if ($FileOnly) {
            $Results[$Results.Count - 1].Fix += '注意：如果员工是用本机账户（电脑名\账户名）登录 Windows 的，不要运行 dsregcmd /leave，改按第 22 章处理（分析文件时脚本判断不了登录账户）。'
        }
    } elseif ($wp -eq 'YES') {
        Add-Result '已注册的工作帐户' '警告' 'WorkplaceJoined : YES（不是加域电脑，添加了工作帐户）' `
            -Reason '这台电脑不在公司域里，只是添加了工作帐户，不是标准的公司电脑。' `
            -Fix @('如果这是公司电脑，请 IT 按公司流程加域。') -Ref ($Chapter -f '第 3 章 3.1 节')
    } elseif ($wp -eq 'NO') {
        Add-Result '双重状态' '通过' 'WorkplaceJoined : NO'
    }

    # 6c 租户（看固定字段的域名，不看「有没有 .com」）
    $tn = $s['TenantName']; $auth = $s['AuthCodeUrl']; if (-not $auth) { $auth = $s['AzureAdPrtAuthority'] }
    if ($tn -or $auth) {
        if ($auth -match '://login\.partner\.microsoftonline\.cn/') {
            Add-Result '注册的租户' '通过' ('TenantName : {0}（世纪互联版）' -f $tn)
        } elseif ($auth -match '://login\.microsoftonline\.com/') {
            Add-Result '注册的租户' '不通过' ('TenantName : {0}，AuthCodeUrl 是国际版 {1}' -f $tn, $auth) `
                -Reason '电脑注册到了国际版或别的公司租户。Office 能装上，但用工作账号登录和激活会出问题，要先处理。' `
                -Fix @('把检查报告发给 IT：IT 检查 AD 里的 SCP 和电脑上的 CDJ\AAD 注册表，改正后用 dsregcmd /leave 清除并在公司内网重新加入。') `
                -Ref ($Chapter -f '第 19 章')
        } else {
            Add-Result '注册的租户' '警告' ('TenantName : {0}' -f $tn) -Fix @('请确认这是你们公司的名称。') -Ref ($Chapter -f '第 19 章')
        }
    }

    # 6d PRT
    $prt = $s['AzureAdPrt']
    if ($prt -eq 'YES') {
        Add-Result '登录凭据 PRT' '通过' ('AzureAdPrt : YES，上次更新 {0}' -f $s['AzureAdPrtUpdateTime'])
    } elseif ($prt -eq 'NO') {
        $err = $s['Server Error Description']
        if ($script:IsLocalAccount) {
            $fix = @('当前是本机账户，拿不到 PRT 是正常的：改用域账号登录 Windows（第 22 章）。')
        } else {
            $fix = @('确认已联网，注销 Windows 后用域账号密码重新登录，再检查一次。')
            if ($err -match 'AADSTS50126') { $fix = @('密码不对或刚改过密码：等 5 分钟，注销后用新密码重新登录。') }
            elseif ($err -match 'AADSTS50034') { $fix = @('云端找不到账号：请 IT 检查账号同步和登录名后缀。') }
            elseif ($err -match 'AADSTS50057|AADSTS50053') { $fix = @('账号被禁用或锁定：请联系 IT。') }
            elseif ($s['HTTP Error'] -and $s['HTTP Error'] -ne '0x0') { $fix = @('网络连不上登录地址：检查网络、VPN，公司有代理时请 IT 检查。') }
        }
        Add-Result '登录凭据 PRT' '警告' ('AzureAdPrt : NO' + $(if ($err) { '；' + $err } else { '' })) `
            -Reason '没有 PRT，Office 打开后不能自动登录和激活；手动登录可能被公司策略拒绝（AADSTS53000 等）。' `
            -Fix $fix -Ref ($Chapter -f '第 13、22 章')
    }
}

# ---------------------------------------------------------------- 7. 网络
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

function Test-Url {
    param([string]$Url, [int]$TimeoutMs = 10000)
    $uri = New-Object System.Uri($Url)
    $proxy = [System.Net.WebRequest]::DefaultWebProxy                  # 系统（Internet 选项）里的代理
    $viaProxy = $false
    if ($proxy) { $viaProxy = -not $proxy.IsBypassed($uri) }
    try {
        $req = [System.Net.WebRequest]::Create($uri)
        $req.Method = 'HEAD'
        $req.Timeout = $TimeoutMs
        $req.Proxy = $proxy
        if ($proxy) { $req.Proxy.Credentials = [System.Net.CredentialCache]::DefaultCredentials }
        $resp = $req.GetResponse(); $code = [int]$resp.StatusCode; $resp.Close()
        return @{ Ok = $true; Info = "HTTP $code" }
    } catch [System.Net.WebException] {
        $r = $_.Exception.Response
        if ($r) {
            $code = [int]$r.StatusCode
            if ($code -eq 407) { return @{ Ok = $false; Info = 'HTTP 407：代理要求身份验证' } }
            if ($code -eq 403 -and $viaProxy) { return @{ Ok = $false; Warn = $true; Info = 'HTTP 403：经过代理，可能被代理拦截' } }
            return @{ Ok = $true; Info = "HTTP $code（服务器有回应，网络是通的）" }
        }
        if (Test-TrustFailure $_.Exception) { return @{ Ok = $false; Trust = $true; Info = $_.Exception.Message } }
        return @{ Ok = $false; Info = $_.Exception.Message }
    } catch {
        if (Test-TrustFailure $_.Exception) { return @{ Ok = $false; Trust = $true; Info = $_.Exception.Message } }
        return @{ Ok = $false; Info = $_.Exception.Message }
    }
}

function Test-Network {
    if ($NoNetwork) { Add-Result '网络' '跳过' '按要求跳过了网络检查'; return }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $targets = @(
        @{ Url = 'https://officecdn.microsoft.com';                          Use = '下载 Office 安装文件'; Must = (-not $OfflineInstall) },
        @{ Url = 'https://officeclient.microsoft.com';                       Use = 'Office 配置和激活';     Must = $true },
        @{ Url = 'https://activation.sls.microsoft.com';                     Use = '激活';                 Must = $true },
        @{ Url = 'https://login.partner.microsoftonline.cn';                 Use = '世纪互联版登录';       Must = $true },
        @{ Url = 'https://portal.partner.microsoftonline.cn';                Use = '门户（下载安装程序）'; Must = (-not $OfflineInstall) },
        @{ Url = 'https://odc.officeapps.live.com';                          Use = 'Office 客户端服务';     Must = $false },
        @{ Url = 'http://crl.microsoft.com';                                 Use = '证书吊销列表';         Must = $false },
        @{ Url = 'https://enterpriseregistration.windows.net';               Use = '设备注册发现';         Must = $false },
        @{ Url = 'https://enterpriseregistration.partner.microsoftonline.cn'; Use = '世纪互联版设备注册';   Must = $false }
    )
    $i = 0
    foreach ($t in $targets) {
        $i++
        # 进度：每个地址开始连接前先显示，连不上时最多等 10 秒
        Write-Host ('      正在连接 {0}/{1}：{2}，用于{3}……' -f $i, $targets.Count, ($t.Url -replace '^https?://', ''), $t.Use) -ForegroundColor DarkGray -NoNewline
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $r = Test-Url $t.Url
        $sw.Stop()
        $res = if ($r.Ok) { '通' } elseif ($r.Warn -or $r.Trust) { '有问题' } else { '连不上' }
        Write-Host (' {0}（{1:N1} 秒）' -f $res, $sw.Elapsed.TotalSeconds) -ForegroundColor $(if ($r.Ok) { 'DarkGray' } else { 'Yellow' })
        $name = '网络：' + ($t.Url -replace '^https?://', '')
        if ($r.Ok) {
            Add-Result $name '通过' ('{0}，{1}' -f $t.Use, $r.Info)
        } elseif ($r.Trust) {
            Add-Result $name '警告' ('{0}，能连上，但证书校验失败' -f $t.Use) `
                -Reason '常见原因是公司代理在做 SSL 检查（替换了证书），或电脑缺少微软根证书。Office 下载、激活、设备注册可能因此失败。' `
                -Fix @('把检查报告发给 IT，请 IT 把这个地址排除在代理的 SSL 检查之外，并确认 Windows 根证书已更新。') `
                -Ref ($Chapter -f '第 4 章 4.4 节')
        } elseif ($r.Warn) {
            Add-Result $name '警告' ('{0}，{1}' -f $t.Use, $r.Info) `
                -Reason '请求经过公司代理，返回了拒绝访问，可能是代理没有放行这个地址。' `
                -Fix @('把检查报告发给 IT，请 IT 确认代理放行了这个地址（地址清单见说明文档附录 B）。') `
                -Ref ($Chapter -f '第 4 章')
        } elseif ($OfflineInstall -and ($t.Url -match 'officecdn|portal\.partner') -and ($r.Info -notlike 'HTTP 407*')) {
            # 离线安装时这两个地址不影响安装和激活，单独给原因和办法
            if ($t.Url -match 'officecdn') {
                $why = '离线安装不需要这个地址；但装好后 Office 默认从这个地址更新，连不上就收不到更新，除非 IT 配置了从共享盘更新。'
                $fix = @('可以继续离线安装，不影响安装和激活。',
                         '需要 Office 自动更新时，请 IT 放行 officecdn.microsoft.com，或按第 23 章 23.6 节第 3 步配置从共享盘更新。')
                $ref = '第 23 章 23.6 节'
            } else {
                $why = '离线安装不需要这个地址；但在门户里查看订阅、注销设备会受影响。'
                $fix = @('可以继续离线安装，不影响安装和激活。',
                         '需要用门户时，换一台能上网的电脑打开门户，或请 IT 放行这个地址。')
                $ref = '第 4 章'
            }
            Add-Result $name '警告' ('{0}，连不上：{1}' -f $t.Use, $r.Info) -Reason $why -Fix $fix -Ref ($Chapter -f $ref)
        } else {
            $lvl = if ($t.Must -or $r.Info -like 'HTTP 407*') { '不通过' } else { '警告' }
            Add-Result $name $lvl ('{0}，连不上：{1}' -f $t.Use, $r.Info) `
                -Reason $(if ($r.Info -like 'HTTP 407*') { '公司代理要求身份验证，Office 和系统账户可能过不了代理，下载、激活或设备注册会失败。' } elseif ($t.Must) { '这个地址连不上，Office 会下载失败或激活失败。' } else { '这个地址连不上，Office 部分功能或混合加入可能失败。' }) `
                -Fix @('确认电脑能上网；在公司外面时先连 VPN。',
                       '把检查报告发给 IT，请 IT 在防火墙和代理上放行这个地址（地址清单见说明文档附录 B）。') `
                -Ref ($Chapter -f '第 4 章')
        }
    }
    if ($IsWin) {
        $script:WinHttpProxy = ((netsh winhttp show proxy 2>&1 | Out-String).Trim() -replace '\s+', ' ')
    }
}

# ---------------------------------------------------------------- 8. 许可证（可选）
function Test-License {
    $manual = @('打开 https://portal.partner.microsoftonline.cn → 右上角头像 →「查看帐户」→「订阅」，看有没有「Microsoft 365 企业应用版」。',
                '没有的话请 IT 在管理中心给你分配 E3，并确认「Microsoft 365 企业应用版」已打开。',
                '想让脚本自动查：运行时加 -CheckLicense -ClientId <应用ID> -TenantId <租户ID>（向 IT 要这两个值，需要 Microsoft.Graph.Authentication 模块）。')
    if (-not $CheckLicense) {
        Add-Result '许可证' '跳过' '没有自动检查（需要加 -CheckLicense 等参数）' `
            -Reason '能不能激活 Office 取决于账号的许可证，脚本默认不登录你的账号，所以没有查。' `
            -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
        return
    }
    if (-not $ClientId -or -not $TenantId) {
        Add-Result '许可证' '跳过' '没有提供 -ClientId 和 -TenantId' `
            -Reason '世纪互联版不能使用微软全球注册的 Graph PowerShell 应用，要用公司自己注册的应用。' `
            -Fix $manual -Ref ($Chapter -f '附录 D 的 D.1 节')
        return
    }
    $mod = Get-Module -ListAvailable Microsoft.Graph.Authentication | Sort-Object Version -Descending | Select-Object -First 1
    if (-not $mod) {
        Add-Result '许可证' '跳过' '电脑上没有 Microsoft.Graph.Authentication 模块，无法自动查' -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
        return
    }
    try {
        Import-Module Microsoft.Graph.Authentication -ErrorAction Stop
        $p = @{ Environment = 'China'; ClientId = $ClientId; TenantId = $TenantId; Scopes = 'User.Read'; ErrorAction = 'Stop' }
        if ($mod.Version.Major -ge 2) { $p['NoWelcome'] = $true }
        Connect-MgGraph @p | Out-Null
        $resp = Invoke-MgGraphRequest -Method GET -Uri 'v1.0/me/licenseDetails' -ErrorAction Stop
        $plans = @($resp.value | ForEach-Object { $_.servicePlans })
        $sku = (@($resp.value | ForEach-Object { $_.skuPartNumber }) -join '、')
        $office = @($plans | Where-Object { $_.servicePlanName -eq 'OFFICESUBSCRIPTION' })
        $status = @($office | ForEach-Object { $_.provisioningStatus })
        if ($status -contains 'Success') {
            Add-Result '许可证' '通过' ('已分配：{0}；Microsoft 365 企业应用版：已启用' -f $sku)
        } elseif (@($status | Where-Object { $_ -like 'Pending*' }).Count) {
            Add-Result '许可证' '警告' ('已分配：{0}；Microsoft 365 企业应用版状态 {1}' -f $sku, ($status -join '、')) `
                -Reason $(if ($status -contains 'PendingActivation') { '许可证已开通，但要管理员手动激活，等待不会自己变好。' } else { '许可证还没开通完成。' }) `
                -Fix $(if ($status -contains 'PendingActivation') { @('请 IT 按说明文档第 9 章 9.5 节的表处理（PendingActivation 要管理员手动激活）。') } else { @('等待一段时间（最长可能 24 小时）后再检查。', '超过 24 小时仍没变成 Success，请 IT 按说明文档第 9 章 9.5 节的表处理。') }) `
                -Ref ($Chapter -f '第 9 章 9.5 节')
        } elseif ($office.Count) {
            Add-Result '许可证' '不通过' ('已分配：{0}；但 Microsoft 365 企业应用版状态是 {1}' -f $sku, ($status -join '、')) `
                -Reason 'E3 已分配，但其中的「Microsoft 365 企业应用版」被关掉了，激活不了。' `
                -Fix @('请 IT 在管理中心 →「用户」→「活动用户」→ 你的账号 →「许可证和应用」→ 展开「应用」，勾选「Microsoft 365 企业应用版」。') `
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
            -Reason '可能是应用 ID 或租户 ID 不对、应用没有授予 User.Read 权限，或者网络不通。' -Fix $manual -Ref ($Chapter -f '第 9 章 9.4 节')
    }
}

# ---------------------------------------------------------------- 输出
function Get-Verdict {
    $fail = @($Results | Where-Object { $_.Level -eq '不通过' })
    $warn = @($Results | Where-Object { $_.Level -eq '警告' })
    if ($FileOnly) {
        if ($fail.Count) { return @{ Text = 'dsreg 文件里有 {0} 项不通过，请按下面的办法处理。' -f $fail.Count; Color = 'Red' } }
        if ($warn.Count) { return @{ Text = 'dsreg 文件里有 {0} 项需要注意。' -f $warn.Count; Color = 'Yellow' } }
        return @{ Text = 'dsreg 文件里的电脑和账号状态正常。'; Color = 'Green' }
    }
    if ($fail.Count) { return @{ Text = '暂时不能安装：有 {0} 项不通过，请先按下面的办法处理。' -f $fail.Count; Color = 'Red' } }
    $adminWarn = @($warn | Where-Object { $_.Name -eq '管理员权限' })
    # 离线安装时，officecdn 和门户的警告不影响安装和激活
    $offWarn = @($warn | Where-Object { $OfflineInstall -and $_.Name -match 'officecdn|portal\.partner' })
    if ($warn.Count -and ($adminWarn.Count + $offWarn.Count) -eq $warn.Count) {
        $t = '条件满足，可以离线安装'
        if (-not $offWarn.Count) { $t = '条件都满足' }
        if ($adminWarn.Count) { $t += '，但你不是本机管理员：请 IT 安装或推送 Office' }
        if ($offWarn.Count) { $t += '；装好后 Office 的自动更新要由 IT 安排（第 23 章 23.6 节）' }
        return @{ Text = $t + '。'; Color = 'Yellow' }
    }
    if ($warn.Count) { return @{ Text = '可以安装，但有 {0} 项需要注意：不处理的话，Office 可能不能自动登录或激活。' -f $warn.Count; Color = 'Yellow' } }
    return @{ Text = '可以安装。'; Color = 'Green' }
}

function Write-Report {
    $mark = @{ '通过' = '[√]'; '警告' = '[!]'; '不通过' = '[×]'; '跳过' = '[-]' }
    $color = @{ '通过' = 'Green'; '警告' = 'Yellow'; '不通过' = 'Red'; '跳过' = 'Gray' }
    $lines = New-Object System.Collections.Generic.List[string]
    $user = if ($IsWin) { (whoami 2>$null | Out-String).Trim() } else { $env:USER }
    $pc = $env:COMPUTERNAME
    if ($FileOnly) {
        $dn = ''
        if ($script:DsregText -and ($script:DsregText -match '(?m)^\s*Device Name\s+:\s*(\S+)')) { $dn = $Matches[1] }
        $pc = $(if ($dn) { $dn + '（来自 dsreg 文件）' } else { '（dsreg 文件里没有电脑名）' })
        $user = '（分析人：' + $user + '）'
    }
    $head = @(
        '====================================================================',
        '  Microsoft 365 企业应用版（Office）安装前检查　世纪互联版 E3',
        '====================================================================',
        ('  时间：{0}　电脑：{1}　账户：{2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm'), $pc, $user),
        ('  准备安装：{0} 位{1}　脚本版本：{2}' -f (Get-BitText $Bitness), $(if ($OfflineInstall) { '（离线安装）' } else { '' }), $ScriptVersion)
    )
    if ($FileOnly) { $head += ('  只分析了文件 {0}；Windows、磁盘、已装 Office、网络等本机项目没有检查' -f $DsregFile) }
    $head += ''
    foreach ($h in $head) { Write-Host $h -ForegroundColor Cyan; $lines.Add($h) }

    foreach ($r in $Results) {
        $l = '{0} {1}：{2}' -f $mark[$r.Level], $r.Name, $r.Detail
        Write-Host $l -ForegroundColor $color[$r.Level]; $lines.Add($l)
    }

    $todo = @($Results | Where-Object { ($_.Level -eq '不通过' -or $_.Level -eq '警告' -or $_.Level -eq '跳过') -and ($_.Reason -or $_.Fix.Count) })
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
    $licSkipped = @($Results | Where-Object { $_.Name -eq '许可证' -and $_.Level -eq '跳过' }).Count -gt 0
    if ($licSkipped -and -not $FileOnly) {
        Write-Host '  注意：许可证没有自动检查，请按上面「许可证」一项的办法在门户里确认。' -ForegroundColor Yellow
    }
    Write-Host $sep -ForegroundColor Cyan
    $lines.Add(''); $lines.Add($sep); $lines.Add('  结论：' + $v.Text)
    if ($licSkipped -and -not $FileOnly) { $lines.Add('  注意：许可证没有自动检查，请按上面「许可证」一项的办法在门户里确认。') }
    if ($script:WinHttpProxy) { $lines.Add('  WinHTTP 代理：' + $script:WinHttpProxy) }
    $lines.Add($sep)

    if ($script:DsregText -and -not $FileOnly) {
        $lines.Add(''); $lines.Add('-------------------- dsregcmd /status 原始输出（给 IT 看）--------------------')
        $lines.Add($script:DsregText)
    }

    if (-not $ReportPath) {
        $dir = $env:USERPROFILE; if (-not $dir) { $dir = (Get-Location).Path }
        $ReportPath = Join-Path $dir 'M365安装检查报告.txt'
    }
    try {
        [System.IO.File]::WriteAllText($ReportPath, ($lines -join "`r`n"), (New-Object System.Text.UTF8Encoding($true)))
        $script:ReportPathUsed = $ReportPath
        Write-Host ''; Write-Host ('报告已保存：' + $ReportPath) -ForegroundColor Cyan
        Write-Host '需要 IT 帮忙时，把这个文件发给 IT（里面有电脑和账号信息，不要发到外部群里）。'
    } catch {
        Write-Host ('报告保存失败：' + $_.Exception.Message) -ForegroundColor Red
    }
}

# ---------------------------------------------------------------- 检查完后打开门户
$PortalUrl = 'https://portal.partner.microsoftonline.cn'
function Open-Portal {
    # 只打开网页，不读取网页内容，也不修改任何设置
    if ($NoBrowser -or $FileOnly -or -not $IsWin) { return }
    $msg = @(
        '',
        '-------------------- 最后一步：在门户里确认（约 30 秒）--------------------',
        ('已经用 Edge 打开 ' + $PortalUrl + '，请看两件事：'),
        '  1. 打开时有没有要求输入密码：不要求、直接进门户，说明网页自动登录正常（PRT 能用）。',
        '     要求输入密码时，先输入工作账号和域密码登录，再看上面「登录凭据 PRT」一项。',
        '  2. 点右上角头像 →「查看帐户」→「订阅」：有「Microsoft 365 企业应用版」，说明许可证没问题。',
        '上面的检查都通过，再加上这两件事都正常，就可以安装 Office，并且装好后会自动登录、自动激活。',
        '（不想自动打开 Edge 时，运行时加 -NoBrowser）'
    )
    try {
        Start-Process -FilePath 'msedge.exe' -ArgumentList $PortalUrl -ErrorAction Stop
    } catch {
        try { Start-Process -FilePath $PortalUrl -ErrorAction Stop; $msg[2] = '没有找到 Edge，已经用默认浏览器打开 ' + $PortalUrl + '，请看两件事：' }
        catch { $msg[2] = '没能自动打开浏览器，请自己用 Edge 打开 ' + $PortalUrl + '，看两件事：' }
    }
    foreach ($m in $msg) { Write-Host $m -ForegroundColor Cyan }
    if ($script:ReportPathUsed) { try { [System.IO.File]::AppendAllText($ReportPathUsed, ("`r`n" + ($msg -join "`r`n")), (New-Object System.Text.UTF8Encoding($false))) } catch { } }
}

# ---------------------------------------------------------------- 主流程
# 进度：每一步开始前显示「[n/总数] 正在检查……」，让操作的人知道程序在运行
$script:StepNo = 0
$script:StepTotal = $(if ($FileOnly) { 1 } else { 8 })
function Show-Step([string]$Text) {
    $script:StepNo++
    Write-Host ('  [{0}/{1}] {2}……' -f $script:StepNo, $script:StepTotal, $Text) -ForegroundColor Cyan
}
Write-Host '正在检查，一般 15–30 秒；有网络地址连不上时，每个多等约 10 秒，最长约 1 分半。请稍候……' -ForegroundColor Cyan
if (-not $FileOnly) {
    Show-Step '检查 Windows 版本';         Test-OSVersion
    Show-Step '检查系统盘空间';             Test-DiskSpace
    Show-Step '检查管理员权限';             Test-AdminRight
    Show-Step '检查电脑上已安装的 Office（要查看已安装软件列表，约几秒）'; Test-ExistingOffice
    Show-Step '检查登录 Windows 的账户';    Test-LogonAccount
}
Show-Step $(if ($FileOnly) { '分析 dsreg 文件' } else { '运行 dsregcmd /status，检查混合加入和 PRT（约几秒）' }); Test-DeviceState
if (-not $FileOnly) {
    Show-Step $(if ($NoNetwork) { '跳过网络检查' } else { '检查网络：依次连接 9 个地址' }); Test-Network
    Show-Step $(if ($CheckLicense) { '查询许可证（会弹出登录窗口）' } else { '许可证（默认不自动查）' }); Test-License
    Write-Host '  检查完成。' -ForegroundColor Cyan
}
Write-Host ''
Write-Report
Open-Portal
