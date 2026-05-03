Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

dotnet restore Mihira.sln
dotnet build Mihira.sln -c Release --no-restore
dotnet test Mihira.sln -c Release --no-build

