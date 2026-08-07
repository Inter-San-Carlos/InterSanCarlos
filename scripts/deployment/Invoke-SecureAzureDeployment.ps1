param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('staging', 'production')]
    [string] $EnvironmentName,

    [Parameter(Mandatory = $true)]
    [string] $ResourceGroup,

    [Parameter(Mandatory = $true)]
    [string] $AppServiceName,

    [switch] $Deploy
)

$ErrorActionPreference = 'Stop'

if ($ResourceGroup -match '^replace-with-' -or
    $AppServiceName -match '^replace-with-') {
    throw 'ResourceGroup y AppServiceName deben ser valores reales, no marcadores replace-with-*.'
}

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$templateFile = Join-Path $repositoryRoot 'infra\azure\main.bicep'
$parameterFile = Join-Path $repositoryRoot (
    "infra\azure\main.$EnvironmentName.bicepparam"
)
$parameterContent = Get-Content -LiteralPath $parameterFile -Raw
$overriddenAppServiceMarker =
    "replace-with-$EnvironmentName-app-name"
$unresolvedMarkers = [regex]::Matches(
        $parameterContent,
        'replace-with-[a-z0-9-]+'
    ) |
    ForEach-Object { $_.Value } |
    Where-Object { $_ -ne $overriddenAppServiceMarker } |
    Sort-Object -Unique

if ($unresolvedMarkers.Count -gt 0) {
    throw (
        'El archivo de parametros contiene marcadores sin resolver: ' +
        ($unresolvedMarkers -join ', ') +
        '. Sustituyalos por valores operativos reales antes del what-if.'
    )
}

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    throw 'Azure CLI (az) no esta instalado o no esta disponible en PATH.'
}

& az account show --output none

if ($LASTEXITCODE -ne 0) {
    throw 'Azure CLI no tiene una sesion autenticada activa.'
}

$operation = if ($Deploy) { 'create' } else { 'what-if' }
$arguments = @(
    'deployment',
    'group',
    $operation,
    '--resource-group',
    $ResourceGroup,
    '--template-file',
    $templateFile,
    '--parameters',
    $parameterFile,
    "appServiceName=$AppServiceName",
    '--mode',
    'Incremental'
)

& az @arguments

if ($LASTEXITCODE -ne 0) {
    throw "Azure deployment group $operation fallo."
}

if (-not $Deploy) {
    Write-Host 'What-if completado. Revise el resultado y vuelva a ejecutar con -Deploy solo despues de aprobarlo.'
}
