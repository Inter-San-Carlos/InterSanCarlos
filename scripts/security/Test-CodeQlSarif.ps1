param(
    [Parameter(Mandatory = $true)]
    [string] $SarifDirectory,

    [double] $MinimumSecuritySeverity = 7.0
)

$ErrorActionPreference = 'Stop'
$files = @(Get-ChildItem -LiteralPath $SarifDirectory -Filter '*.sarif' -File -Recurse)

if ($files.Count -eq 0) {
    throw "CodeQL no produjo archivos SARIF en $SarifDirectory."
}

$blockingFindings = @()

foreach ($file in $files) {
    $sarif = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json

    foreach ($run in @($sarif.runs)) {
        $rules = @($run.tool.driver.rules)

        foreach ($result in @($run.results)) {
            $rule = $null

            if ($null -ne $result.ruleIndex -and
                [int]$result.ruleIndex -lt $rules.Count) {
                $rule = $rules[[int]$result.ruleIndex]
            }
            elseif ($result.ruleId) {
                $rule = $rules |
                    Where-Object { $_.id -eq $result.ruleId } |
                    Select-Object -First 1
            }

            if ($null -eq $rule) {
                continue
            }

            $severityProperty = $rule.properties.PSObject.Properties[
                'security-severity'
            ]
            $severity = 0.0

            if ($null -eq $severityProperty -or
                -not [double]::TryParse(
                    [string]$severityProperty.Value,
                    [Globalization.NumberStyles]::Float,
                    [Globalization.CultureInfo]::InvariantCulture,
                    [ref]$severity)) {
                continue
            }

            if ($severity -lt $MinimumSecuritySeverity) {
                continue
            }

            $message = if ($result.message.text) {
                [string]$result.message.text
            }
            else {
                [string]$rule.shortDescription.text
            }

            $blockingFindings += [pscustomobject]@{
                RuleId = [string]$rule.id
                Severity = $severity
                Message = $message
                File = $file.Name
            }
        }
    }
}

foreach ($finding in $blockingFindings) {
    Write-Output (
        "::error title=CodeQL {0} severity {1}::{2}" -f
        $finding.RuleId,
        $finding.Severity,
        $finding.Message
    )
}

if ($blockingFindings.Count -gt 0) {
    throw "CodeQL detecto $($blockingFindings.Count) hallazgos con severidad de seguridad igual o mayor a $MinimumSecuritySeverity."
}

Write-Host 'CodeQL no detecto hallazgos High/Critical.'
