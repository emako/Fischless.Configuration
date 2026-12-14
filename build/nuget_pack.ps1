$ErrorActionPreference = 'Stop'

Write-Host @"
███╗   ██╗██╗   ██╗ ██████╗ ███████╗████████╗
████╗  ██║██║   ██║██╔════╝ ██╔════╝╚══██╔══╝
██╔██╗ ██║██║   ██║██║  ███╗█████╗     ██║   
██║╚██╗██║██║   ██║██║   ██║██╔══╝     ██║   
██║ ╚████║╚██████╔╝╚██████╔╝███████╗   ██║   
╚═╝  ╚═══╝ ╚═════╝  ╚═════╝ ╚══════╝   ╚═╝   
"@

$Root = Split-Path $PSScriptRoot -Parent
$OutDir = Join-Path $PSScriptRoot ''
$Projects = @(
    'Fischless.Configuration'
    'Fischless.Configuration.Json'
    'Fischless.Configuration.Yaml'
)

foreach ($Name in $Projects) {
    $ProjectDir = Join-Path $Root "src\$Name"
    Push-Location $ProjectDir
    try {
        Write-Host "==> $Name" -ForegroundColor Cyan
        dotnet restore
        if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed for $Name" }
        dotnet build -c Release
        if ($LASTEXITCODE -ne 0) { throw "dotnet build failed for $Name" }
        dotnet pack -c Release -o $OutDir
        if ($LASTEXITCODE -ne 0) { throw "dotnet pack failed for $Name" }
    }
    finally {
        Pop-Location
    }
}

Write-Host "Done. Packages: $OutDir" -ForegroundColor Green
Pause
