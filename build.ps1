param(
    [string]$Dotnet = 'dotnet',
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'artifacts')
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$project = Join-Path $PSScriptRoot 'src\Centik\Centik.csproj'
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $outputPath | Out-Null
& $Dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -o $outputPath --nologo
if ($LASTEXITCODE -ne 0) { throw 'Yayınlama başarısız.' }
$executable = Join-Path $outputPath 'Centik.exe'
Copy-Item -LiteralPath $executable -Destination (Join-Path $outputPath 'Centik-win-x64-Setup.exe') -Force
$test = Start-Process -FilePath $executable -ArgumentList @('--self-test', '--report', ('"' + (Join-Path $outputPath 'self-test.txt') + '"')) -WindowStyle Hidden -PassThru -Wait
Get-Content (Join-Path $outputPath 'self-test.txt')
if ($test.ExitCode -ne 0) { throw 'Kendi kendine test başarısız.' }
Write-Output "Tamamlandı: $outputPath"
