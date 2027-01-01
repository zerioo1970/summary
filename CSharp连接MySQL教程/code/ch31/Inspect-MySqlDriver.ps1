# 在网站解决方案目录执行，只读取文件和程序集信息，不修改网站。
$project = Get-ChildItem -Filter *.csproj -Recurse | Select-Object -First 1
"项目文件: " + $(if ($project) { $project.FullName } else { "未找到，可能是 Web Site" })

Get-ChildItem -Path . -Filter packages.config -Recurse -ErrorAction SilentlyContinue |
    ForEach-Object { "packages.config: $($_.FullName)" }

Get-ChildItem -Path . -Filter web.config -Recurse -ErrorAction SilentlyContinue |
    Select-String -Pattern 'MySql|assemblyBinding|connectionStrings' |
    ForEach-Object { "$($_.Path):$($_.LineNumber): $($_.Line.Trim())" }

Get-ChildItem -Path . -Filter MySql.Data.dll -Recurse -ErrorAction SilentlyContinue |
    ForEach-Object {
        $name = [Reflection.AssemblyName]::GetAssemblyName($_.FullName)
        "DLL: $($_.FullName)  AssemblyVersion=$($name.Version)"
    }

Get-ChildItem 'C:\Windows\Microsoft.NET\assembly' -Filter MySql.Data.dll -Recurse `
    -ErrorAction SilentlyContinue |
    ForEach-Object { "GAC: $($_.FullName)" }
