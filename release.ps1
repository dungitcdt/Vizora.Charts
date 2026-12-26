[CmdletBinding()]
param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Push-Location $PSScriptRoot
try {
    function Invoke-VizoraSdk {
        & dotnet @args
        if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
    }
    if (!$SkipBuild) { Invoke-VizoraSdk build Vizora.Charts.sln -c Release --disable-build-servers --verbosity quiet }
    $test = '.\tests\Vizora.Charts.Tests\bin\Release\net48\Vizora.Charts.Tests.exe'
    $results = & $test
    if ($LASTEXITCODE -ne 0) { throw 'Test failure' }
    Write-Output "Checks passed: $($results.Count)"
    $api = & $test --api
    if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate public API' }
    $diff = Compare-Object -CaseSensitive (Get-Content -Encoding utf8 PublicAPI.txt) $api
    if ($diff) { $diff | Format-Table; throw 'API differs from PublicAPI.txt' }
    Write-Output "Public API verified: $($api.Count)"
    foreach ($name in 'Core','WinForms','Wpf','Web') {
        Invoke-VizoraSdk pack "src\Vizora.Charts.$name\Vizora.Charts.$name.csproj" -c Release --no-build --disable-build-servers --verbosity minimal
    }
    $feed = (Resolve-Path 'artifacts\packages').Path
    $scratch = Join-Path $PSScriptRoot ('artifacts\smoke-' + [guid]::NewGuid().ToString('N'))
    foreach ($name in 'WinForms','Wpf') {
        $app = "Smoke.$name"
        $folder = Join-Path $scratch $app
        New-Item -ItemType Directory -Path $folder | Out-Null
        Copy-Item -LiteralPath "tests\$app\$app.csproj","tests\$app\Program.cs" -Destination $folder
        $project = Join-Path $folder "$app.csproj"
        Invoke-VizoraSdk restore $project --source $feed --packages "$folder\.packages" --disable-build-servers --verbosity quiet
        Invoke-VizoraSdk build $project -c Release --no-restore --disable-build-servers --verbosity quiet
        & "$folder\bin\Release\net48\$app.exe"
        if ($LASTEXITCODE -ne 0) { throw "$app package test failed" }
    }
    & $test --dpi
    if ($LASTEXITCODE -ne 0) { throw 'DPI checks failed' }
    $metrics = & $test --benchmark
    if ($LASTEXITCODE -ne 0) { throw 'Benchmark failed' }
    $metrics | Set-Content -Encoding utf8 artifacts\benchmark.csv
    $metrics
}
finally { Pop-Location }
