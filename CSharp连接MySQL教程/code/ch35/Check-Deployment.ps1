param(
    [Parameter(Mandatory=$true)][string]$SitePath,
    [Parameter(Mandatory=$true)][string]$MySqlHost,
    [int]$MySqlPort = 3306
)

$requiredDlls = @(
    'BouncyCastle.Cryptography.dll', 'Google.Protobuf.dll',
    'K4os.Compression.LZ4.dll', 'K4os.Compression.LZ4.Streams.dll',
    'K4os.Hash.xxHash.dll', 'MySql.Data.dll', 'System.Buffers.dll',
    'System.Configuration.ConfigurationManager.dll', 'System.IO.Pipelines.dll',
    'System.Memory.dll', 'System.Numerics.Vectors.dll',
    'System.Runtime.CompilerServices.Unsafe.dll',
    'System.Threading.Tasks.Extensions.dll', 'ZstdSharp.dll'
)

"站点目录: $SitePath"
if (-not (Test-Path (Join-Path $SitePath 'Web.config'))) {
    throw '缺少 Web.config'
}

$missing = @()
foreach ($dll in $requiredDlls) {
    $path = Join-Path (Join-Path $SitePath 'bin') $dll
    if (-not (Test-Path $path)) { $missing += $dll }
}
if ($missing.Count -eq 0) {
    'bin 依赖检查: 14 个文件齐全'
} else {
    'bin 缺少: ' + ($missing -join ', ')
}

$mysqlDll = Join-Path (Join-Path $SitePath 'bin') 'MySql.Data.dll'
if (Test-Path $mysqlDll) {
    $version = [Reflection.AssemblyName]::GetAssemblyName($mysqlDll).Version
    "MySql.Data AssemblyVersion: $version"
}

[xml]$configXml = Get-Content (Join-Path $SitePath 'Web.config') -Raw
$systemWeb = $configXml.configuration.'system.web'
"customErrors=On: " + ($systemWeb.customErrors.mode -eq 'On')
"debug=false: " + ([string]$systemWeb.compilation.debug -eq 'false')

$network = Test-NetConnection $MySqlHost -Port $MySqlPort -WarningAction SilentlyContinue
"MySQL 网络 $($network.RemoteAddress):$MySqlPort = $($network.TcpTestSucceeded)"
