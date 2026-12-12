$ErrorActionPreference = 'Continue'
$root = 'D:\temp\ANDIRIT-MCP-HARDENING-03\ANDIRIT-MCP-PROD-01'
$env:NUGET_PACKAGES = "$root\nupackages"
$env:DOTNET_CLI_HOME = "$root\scratch\dotnet-home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location $root
& dotnet build scratch/DogfoodRunner/DogfoodRunner.csproj -c Release --nologo 2>&1 | Select-Object -Last 1
$serverDll = 'D:\temp\ANDIRIT-MCP-RELEASE-QUAL-01\cleanroom\publish\Andirit.Mcp.Server.dll'
$runner = "$root\scratch\DogfoodRunner\bin\Release\net10.0\DogfoodRunner.dll"
& dotnet $runner $serverDll 'D:\projects\Andirit\src\Andirit' 'andirit-core' 2>&1 | Out-File "$root\scratch\dogfood.log" -Encoding utf8
Get-Content "$root\scratch\dogfood.log"
Copy-Item 'C:\Users\Laszlos\AppData\Local\Temp\dogfood-results.json' "$root\scratch\dogfood-results.json" -ErrorAction SilentlyContinue