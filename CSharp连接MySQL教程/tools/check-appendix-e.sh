#!/bin/bash
# 编译并运行附录 E 控制台模板，再按 .NET Framework 4.8 编译 WebForm 模板。
set -e
ROOT=$(cd "$(dirname "$0")/.." && pwd)
T=/projects/sandbox/.tools
export HOME=$T/home DOTNET_CLI_HOME=$T/home DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
SETUP=$T/appendix-e-setup.sh
cat > "$SETUP" <<SETUP_SH
$T/mysql84/bin/mysql -uroot -pRoot#2026 -S $T/run/mysql.sock < "$ROOT/code/appendix-e/setup-procedure.sql"
SETUP_SH
bash "$ROOT/tools/db.sh" "$SETUP"
bash "$ROOT/tools/cs.sh" "$ROOT/code/appendix-e/AppendixETemplates"
B=$T/cs/AppendixEWebForm; rm -rf "$B"; mkdir -p "$B"
cp "$ROOT/code/appendix-e/AppendixETemplates/InvoiceTemplates.cs" "$B/"
cp "$ROOT/code/appendix-e/WebForm/ErrorLogger.cs" "$B/"
cp "$ROOT/code/appendix-e/WebForm/SafeInvoices.aspx.cs" "$B/"
cat > "$B/AppendixEWebForm.csproj" <<'PROJECT'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net48</TargetFramework><LangVersion>7.3</LangVersion><OutputType>Library</OutputType><NoWarn>NU1903;NU1902;NU1901;NU1904</NoWarn></PropertyGroup>
  <ItemGroup><PackageReference Include="MySql.Data" Version="26.10.0" /></ItemGroup>
  <ItemGroup><Reference Include="System.Configuration" /><Reference Include="System.Data" /><Reference Include="System.Web" /></ItemGroup>
</Project>
PROJECT
(cd "$B" && timeout 170 dotnet build -nologo -v q -clp:NoSummary -o out)
echo "WebForm net48 编译通过"
