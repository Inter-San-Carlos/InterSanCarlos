param(
    [Parameter(Mandatory = $true)]
    [string] $Solution,

    [Parameter(Mandatory = $true)]
    [string] $ReportPath
)

$ErrorActionPreference = 'Stop'
$reportDirectory = Split-Path -Parent $ReportPath
New-Item -ItemType Directory -Path $reportDirectory -Force | Out-Null

$json = dotnet list $Solution package --vulnerable --include-transitive --format json
if ($LASTEXITCODE -ne 0) {
    throw 'dotnet list package no pudo completar el analisis.'
}

$json | Set-Content -LiteralPath $ReportPath -Encoding utf8
$report = $json | ConvertFrom-Json
$vulnerabilities = @()

function Find-Vulnerabilities {
    param([object] $Node)

    if ($null -eq $Node) {
        return
    }

    if ($Node -is [System.Collections.IEnumerable] -and
        $Node -isnot [string]) {
        foreach ($item in $Node) {
            Find-Vulnerabilities -Node $item
        }
        return
    }

    foreach ($property in $Node.PSObject.Properties) {
        if ($property.Name -eq 'vulnerabilities') {
            foreach ($vulnerability in @($property.Value)) {
                $script:vulnerabilities += $vulnerability
            }
        }
        else {
            Find-Vulnerabilities -Node $property.Value
        }
    }
}

Find-Vulnerabilities -Node $report

if ($vulnerabilities.Count -gt 0) {
    throw "Se detectaron $($vulnerabilities.Count) vulnerabilidades NuGet."
}

Write-Host 'No se detectaron vulnerabilidades NuGet.'
