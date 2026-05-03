param(
  [ValidateSet("win-x64","linux-x64","osx-x64")]
  [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

dotnet publish .\Mihira.App\Mihira.App.csproj `
  -c Release `
  -r $Runtime `
  --self-contained true `
  /p:PublishSingleFile=true

Write-Host "发布完成：Mihira.App\bin\Release\net8.0\$Runtime\publish\"

