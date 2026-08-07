param(
    [Parameter(Mandatory = $true)]
    [string] $Version,

    [Parameter(Mandatory = $true)]
    [string] $ReportPath
)

$ErrorActionPreference = 'Stop'
$reportDirectory = Split-Path -Parent $ReportPath
New-Item -ItemType Directory -Path $reportDirectory -Force | Out-Null

$archive = Join-Path $env:RUNNER_TEMP "gitleaks_$Version`_linux_x64.tar.gz"
$checksumFile = Join-Path $env:RUNNER_TEMP "gitleaks_$Version`_checksums.txt"
$downloadBase = "https://github.com/gitleaks/gitleaks/releases/download/v$Version"

Invoke-WebRequest "$downloadBase/gitleaks_$Version`_linux_x64.tar.gz" -OutFile $archive
Invoke-WebRequest "$downloadBase/gitleaks_$Version`_checksums.txt" -OutFile $checksumFile

$expectedLine = Get-Content -LiteralPath $checksumFile |
    Where-Object { $_ -match "gitleaks_$([regex]::Escape($Version))_linux_x64.tar.gz$" } |
    Select-Object -First 1

if (-not $expectedLine) {
    throw 'No se encontro el checksum publicado para Gitleaks.'
}

$expectedHash = ($expectedLine -split '\s+')[0].ToUpperInvariant()
$actualHash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash

if ($actualHash -ne $expectedHash) {
    throw 'El checksum del binario de Gitleaks no coincide.'
}

$extractDirectory = Join-Path $env:RUNNER_TEMP "gitleaks-$Version"
New-Item -ItemType Directory -Path $extractDirectory -Force | Out-Null
tar -xzf $archive -C $extractDirectory

& (Join-Path $extractDirectory 'gitleaks') git --redact --report-format sarif --report-path $ReportPath
if ($LASTEXITCODE -ne 0) {
    throw 'Gitleaks detecto uno o mas secretos.'
}
