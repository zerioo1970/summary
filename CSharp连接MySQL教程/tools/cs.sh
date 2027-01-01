#!/bin/bash
# 编译并运行一个控制台示例（code/chNN/项目名/ 下的 *.cs 和 App.config），运行时 MySQL 处于启动状态。
# 用法：bash tools/cs.sh code/ch05/Ch05Demo            （NODB=1 不启动 MySQL）
#       IN="第一行\n第二行" bash tools/cs.sh ...         （给程序的键盘输入）
#       SED='s/Pwd=Inv#App2027/Pwd=wrong/' bash tools/cs.sh ...   （运行前临时改代码，演示「改错一处」）
# 读者用的是 .NET Framework 4.8；写作环境是 Linux，用 .NET 8 + 同一个 NuGet 包编译运行。
# LangVersion 固定为 7.3（.NET Framework 4.8 项目默认的 C# 版本），保证代码在读者的项目里也能编译。
set -e
TOOLS=$(cd "$(dirname "$0")" && pwd)
T=/projects/sandbox/.tools; SRC=$(cd "$1" && pwd); NAME=$(basename "$SRC")
export HOME=$T/home DOTNET_CLI_HOME=$T/home DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 TZ=Asia/Shanghai
B=$T/cs/$NAME; F=$T/cs/$NAME.fw48; rm -rf $B $F; mkdir -p $B $F
cp "$SRC"/*.cs $B/
[ -f "$SRC/App.config" ] && cp "$SRC/App.config" $B/App.config
# configSource 引用的外部配置文件也要复制到运行目录
for C in "$SRC"/*.private.config; do [ -f "$C" ] && cp "$C" $B/; done
# 读者的 MySQL 在 192.168.1.60；写作环境在本机
FILES=$(ls $B/*.cs $B/*.config 2>/dev/null || true)
sed -i 's/192\.168\.1\.60/127.0.0.1/g' $FILES
if [ -n "$SED" ]; then sed -i "$SED" $FILES; fi
PKG='<PackageReference Include="MySql.Data" Version="26.10.0" />'
grep -q 'using MySqlConnector;' $B/*.cs && PKG='<PackageReference Include="MySqlConnector" Version="3.1.1" /><PackageReference Include="System.Configuration.ConfigurationManager" Version="10.0.8" />'
PKG48="$PKG"
grep -q 'using MySqlConnector;' $B/*.cs && PKG48='<PackageReference Include="MySqlConnector" Version="3.1.1" />'
grep -q 'System.Data.SqlClient' $B/*.cs && PKG="$PKG<PackageReference Include=\"System.Data.SqlClient\" Version=\"4.9.0\" />"
if [ -n "$NOPKG" ]; then PKG=''; PKG48=''; fi
cat > $B/$NAME.csproj <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>7.3</LangVersion>
    <Nullable>disable</Nullable><ImplicitUsings>disable</ImplicitUsings><AssemblyName>$NAME</AssemblyName>
    <NoWarn>NU1903;NU1902;NU1901;NU1904</NoWarn><InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>
  <ItemGroup>$PKG</ItemGroup>
  <ItemGroup><None Include="App.config" Condition="Exists('App.config')" Link="$NAME.dll.config" CopyToOutputDirectory="PreserveNewest" /></ItemGroup>
  <ItemGroup><None Include="*.private.config" CopyToOutputDirectory="PreserveNewest" /></ItemGroup>
</Project>
XML
# 另外按 .NET Framework 4.8 编译一次（用微软的 4.8 引用程序集），确认代码在读者的项目里也能编译；不运行
cp $B/*.cs $F/
if [ -f $B/App.config ]; then cp $B/App.config $F/; fi
cat > $F/$NAME.csproj <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net48</TargetFramework><LangVersion>7.3</LangVersion>
    <AssemblyName>$NAME</AssemblyName><AutoGenerateBindingRedirects>true</AutoGenerateBindingRedirects><NoWarn>NU1903;NU1902;NU1901;NU1904</NoWarn>
  </PropertyGroup>
  <ItemGroup>$PKG48</ItemGroup>
  <ItemGroup><Reference Include="System.Configuration" /><Reference Include="System.Data" /><Reference Include="System.Transactions" /></ItemGroup>
</Project>
XML
cd $B
if [ -z "$NOFW" ] && ! (cd $F && timeout 170 dotnet build -nologo -v q -clp:NoSummary -o out > build.log 2>&1); then
  echo '[.NET Framework 4.8 编译失败]'; grep -E 'error' $F/build.log | sed -e "s#$F/##" -e 's/ \[.*csproj\]//' | sort -u
  [ -z "$NOPKG" ] && exit 1
fi
if ! timeout 170 dotnet build -nologo -v q -clp:NoSummary -o out > build.log 2>&1; then
  grep -E 'error|warning CS' build.log | sed -e "s#$B/##" -e 's/ \[.*csproj\]//' | sort -u; exit 1
fi
printf '%b' "${IN:-}" > in.txt
echo "cd $B/out && timeout 60 dotnet $NAME.dll < ../in.txt" > run.sh
if [ -n "$NODB" ]; then bash run.sh; else bash "$TOOLS/db.sh" run.sh; fi
