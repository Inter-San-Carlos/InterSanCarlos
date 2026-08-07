$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'TlsCertificateExpiryPolicy.ps1')

function Assert-PolicyPasses {
    param([Parameter(Mandatory = $true)][int] $RemainingDays)

    Assert-TlsCertificateExpiry `
        -HostName 'policy-test.invalid' `
        -RemainingDays $RemainingDays `
        -WarningDays 30 `
        -UrgentDays 14 `
        -CriticalDays 7 `
        -FailOnWarning |
        Out-Null
}

function Assert-PolicyFails {
    param(
        [Parameter(Mandatory = $true)]
        [int] $RemainingDays,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedMessage
    )

    try {
        Assert-TlsCertificateExpiry `
            -HostName 'policy-test.invalid' `
            -RemainingDays $RemainingDays `
            -WarningDays 30 `
            -UrgentDays 14 `
            -CriticalDays 7 `
            -FailOnWarning |
            Out-Null
    }
    catch {
        if ($_.Exception.Message -notmatch $ExpectedMessage) {
            throw
        }

        return
    }

    throw "La politica TLS no fallo para RemainingDays=$RemainingDays."
}

Assert-PolicyPasses -RemainingDays 31
Assert-PolicyFails `
    -RemainingDays 30 `
    -ExpectedMessage 'umbral preventivo'
Assert-PolicyFails `
    -RemainingDays 14 `
    -ExpectedMessage 'umbral urgente'
Assert-PolicyFails `
    -RemainingDays 7 `
    -ExpectedMessage 'umbral critico'
Assert-PolicyFails `
    -RemainingDays 0 `
    -ExpectedMessage 'umbral critico'

Write-Host 'La politica de expiracion TLS aprobo los limites 30/14/7.'
