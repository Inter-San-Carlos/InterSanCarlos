param(
    [Parameter(Mandatory = $true)]
    [string] $HostName,

    [int] $Port = 443,

    [int] $WarningDays = 30,

    [int] $UrgentDays = 14,

    [int] $CriticalDays = 7,

    [string] $ReportPath = 'artifacts/tls-certificate.json',

    [switch] $FailOnWarning
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'TlsCertificateExpiryPolicy.ps1')
$client = [System.Net.Sockets.TcpClient]::new()

try {
    $client.Connect($HostName, $Port)
    $stream = [System.Net.Security.SslStream]::new(
        $client.GetStream(),
        $false,
        { param($sender, $certificate, $chain, $errors) return $errors -eq [System.Net.Security.SslPolicyErrors]::None }
    )
    $stream.AuthenticateAsClient($HostName)
    $certificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new(
        $stream.RemoteCertificate
    )
    $expiresAtUtc = $certificate.NotAfter.ToUniversalTime()
    $remaining = $expiresAtUtc - [DateTime]::UtcNow
    $remainingDays = [math]::Floor($remaining.TotalDays)
    $report = [ordered]@{
        hostName = $HostName
        subject = $certificate.Subject
        issuer = $certificate.Issuer
        thumbprint = $certificate.Thumbprint
        expiresAtUtc = $expiresAtUtc.ToString('o')
        remainingDays = $remainingDays
        checkedAtUtc = [DateTime]::UtcNow.ToString('o')
    }

    $directory = Split-Path -Parent $ReportPath
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $report | ConvertTo-Json | Set-Content -LiteralPath $ReportPath -Encoding utf8

    Assert-TlsCertificateExpiry `
        -HostName $HostName `
        -RemainingDays $remainingDays `
        -WarningDays $WarningDays `
        -UrgentDays $UrgentDays `
        -CriticalDays $CriticalDays `
        -FailOnWarning:$FailOnWarning

    Write-Host "Certificado valido por $remainingDays dias."
}
finally {
    $client.Dispose()
}
