function Assert-TlsCertificateExpiry {
    param(
        [Parameter(Mandatory = $true)]
        [string] $HostName,

        [Parameter(Mandatory = $true)]
        [int] $RemainingDays,

        [int] $WarningDays = 30,

        [int] $UrgentDays = 14,

        [int] $CriticalDays = 7,

        [switch] $FailOnWarning
    )

    if ($CriticalDays -lt 0 -or
        $UrgentDays -le $CriticalDays -or
        $WarningDays -le $UrgentDays) {
        throw 'Los umbrales TLS deben cumplir 0 <= CriticalDays < UrgentDays < WarningDays.'
    }

    if ($RemainingDays -le $CriticalDays) {
        Write-Output "::error title=TLS certificate 7-day critical alert::Certificate for $HostName expires in $RemainingDays days."
        throw 'El certificado TLS esta vencido o dentro del umbral critico.'
    }

    if ($RemainingDays -le $UrgentDays) {
        $annotation = if ($FailOnWarning) { 'error' } else { 'warning' }
        Write-Output "::$annotation title=TLS certificate 14-day urgent alert::Certificate for $HostName expires in $RemainingDays days."

        if ($FailOnWarning) {
            throw 'El certificado TLS esta dentro del umbral urgente.'
        }

        return
    }

    if ($RemainingDays -le $WarningDays) {
        $annotation = if ($FailOnWarning) { 'error' } else { 'warning' }
        Write-Output "::$annotation title=TLS certificate 30-day warning alert::Certificate for $HostName expires in $RemainingDays days."

        if ($FailOnWarning) {
            throw 'El certificado TLS esta dentro del umbral preventivo.'
        }
    }
}
