param(
    [Parameter(Mandatory = $true)]
    [string] $TemplatePath,

    [string] $ReportPath = 'artifacts/azure-security-invariants.json'
)

$ErrorActionPreference = 'Stop'
$template = Get-Content -LiteralPath $TemplatePath -Raw |
    ConvertFrom-Json
$resources = @($template.resources)
$results = @()

function Add-SecurityInvariant {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Name,

        [Parameter(Mandatory = $true)]
        [bool] $Passed,

        [Parameter(Mandatory = $true)]
        [string] $Expected
    )

    $script:results += [pscustomobject]@{
        name = $Name
        passed = $Passed
        expected = $Expected
    }
}

function Get-ResourcesByType {
    param([Parameter(Mandatory = $true)][string] $Type)

    return @($resources | Where-Object {
        [string]::Equals(
            [string] $_.type,
            $Type,
            [StringComparison]::OrdinalIgnoreCase)
    })
}

$profile = Get-ResourcesByType 'Microsoft.Cdn/profiles' |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'front-door-premium' `
    -Passed ($profile.sku.name -eq 'Premium_AzureFrontDoor') `
    -Expected 'Azure Front Door Premium SKU'

$customDomain = Get-ResourcesByType `
        'Microsoft.Cdn/profiles/customDomains' |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'managed-certificate' `
    -Passed (
        $customDomain.properties.tlsSettings.certificateType -eq
            'ManagedCertificate') `
    -Expected 'Front Door managed certificate'
Add-SecurityInvariant `
    -Name 'tls12-2023-policy' `
    -Passed (
        $customDomain.apiVersion -eq '2025-04-15' -and
        $customDomain.properties.tlsSettings.cipherSuiteSetType -eq
            'TLS12_2023') `
    -Expected 'Stable API with TLS12_2023 (TLS 1.2 minimum, TLS 1.3 preferred)'

$route = Get-ResourcesByType `
        'Microsoft.Cdn/profiles/afdEndpoints/routes' |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'front-door-https-only-origin' `
    -Passed (
        $route.properties.forwardingProtocol -eq 'HttpsOnly' -and
        $route.properties.httpsRedirect -eq 'Enabled' -and
        $route.properties.linkToDefaultDomain -eq 'Disabled') `
    -Expected 'HTTPS redirect, HTTPS-only origin, default endpoint disabled'

$waf = Get-ResourcesByType `
        'Microsoft.Network/FrontDoorWebApplicationFirewallPolicies' |
    Select-Object -First 1
$managedRuleSets = @($waf.properties.managedRules.managedRuleSets)
$defaultRuleSet = $managedRuleSets | Where-Object {
    $_.ruleSetType -eq 'Microsoft_DefaultRuleSet'
} | Select-Object -First 1
$botRuleSet = $managedRuleSets | Where-Object {
    $_.ruleSetType -eq 'Microsoft_BotManagerRuleSet'
} | Select-Object -First 1
$rateLimitRules = @($waf.properties.customRules.rules | Where-Object {
    $_.ruleType -eq 'RateLimitRule' -and
    $_.enabledState -eq 'Enabled' -and
    $_.action -eq 'Block'
})
$scrubRules = @($waf.properties.policySettings.logScrubbing.scrubbingRules)
Add-SecurityInvariant `
    -Name 'waf-prevention' `
    -Passed (
        $waf.properties.policySettings.enabledState -eq 'Enabled' -and
        $waf.properties.policySettings.mode -eq 'Prevention' -and
        $waf.properties.policySettings.requestBodyCheck -eq 'Enabled') `
    -Expected 'Enabled WAF Prevention with request-body inspection'
Add-SecurityInvariant `
    -Name 'waf-managed-rules' `
    -Passed (
        $defaultRuleSet.ruleSetVersion -eq '2.1' -and
        $defaultRuleSet.ruleSetAction -eq 'Block' -and
        $botRuleSet.ruleSetVersion -eq '1.1' -and
        $botRuleSet.ruleSetAction -eq 'Block') `
    -Expected 'Microsoft Default Rule Set 2.1 and Bot Manager 1.1 in Block'
Add-SecurityInvariant `
    -Name 'waf-rate-limits' `
    -Passed ($rateLimitRules.Count -ge 2) `
    -Expected 'Blocking global and authentication rate limits'
Add-SecurityInvariant `
    -Name 'waf-log-scrubbing' `
    -Passed (
        $waf.properties.policySettings.logScrubbing.state -eq 'Enabled' -and
        @($scrubRules | Where-Object {
            $_.matchVariable -eq 'RequestCookieNames' -and
            $_.state -eq 'Enabled'
        }).Count -ge 1 -and
        @($scrubRules | Where-Object {
            $_.matchVariable -eq 'RequestHeaderNames' -and
            $_.selector -eq 'Authorization' -and
            $_.state -eq 'Enabled'
        }).Count -ge 1) `
    -Expected 'Cookie and Authorization values scrubbed from WAF logs'

$securityPolicy = Get-ResourcesByType `
        'Microsoft.Cdn/profiles/securityPolicies' |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'waf-domain-association' `
    -Passed (
        $securityPolicy.properties.parameters.type -eq
            'WebApplicationFirewall' -and
        @($securityPolicy.properties.parameters.associations).Count -ge 1) `
    -Expected 'WAF associated with the custom domain'

$webConfig = Get-ResourcesByType 'Microsoft.Web/sites/config' |
    Where-Object {
        $_.properties.ipSecurityRestrictionsDefaultAction
    } |
    Select-Object -First 1
$frontDoorRestriction = @($webConfig.properties.ipSecurityRestrictions) |
    Where-Object {
        $_.action -eq 'Allow' -and
        $_.tag -eq 'ServiceTag' -and
        $_.ipAddress -eq 'AzureFrontDoor.Backend'
    } |
    Select-Object -First 1
$frontDoorHeader = $frontDoorRestriction.headers.PSObject.Properties[
    'x-azure-fdid'
]
Add-SecurityInvariant `
    -Name 'origin-default-deny' `
    -Passed (
        $webConfig.properties.ipSecurityRestrictionsDefaultAction -eq
            'Deny' -and
        $webConfig.properties.scmIpSecurityRestrictionsUseMain -eq $true) `
    -Expected 'App Service and SCM restrictions default to deny'
Add-SecurityInvariant `
    -Name 'origin-front-door-id' `
    -Passed (
        $null -ne $frontDoorRestriction -and
        $null -ne $frontDoorHeader -and
        @($frontDoorHeader.Value).Count -eq 1) `
    -Expected 'Origin allows only AzureFrontDoor.Backend with this profile x-azure-fdid'
Add-SecurityInvariant `
    -Name 'origin-transport' `
    -Passed (
        $webConfig.properties.minTlsVersion -eq '1.2' -and
        $webConfig.properties.ftpsState -eq 'Disabled') `
    -Expected 'Origin minimum TLS 1.2 and FTPS disabled'

$appSettings = Get-ResourcesByType 'Microsoft.Web/sites/config' |
    Where-Object { [string] $_.properties -match 'MfaPolicy' } |
    Select-Object -First 1
$appSettingsExpression = [string] $appSettings.properties
$requiredAppSettingFragments = @(
    'Cors__Enabled',
    'false',
    'MfaPolicy__RequireMfaForHighRiskSessions',
    'super_admin',
    'admin_club',
    'medical_staff',
    'MfaPolicy__RecoveryCodeCount',
    'MfaPolicy__ChallengeDurationMinutes',
    'MfaPolicy__MaximumChallengeAttempts',
    'AuthenticationSessions__SessionDurationHours',
    'AuthenticationSessions__PrivilegedSessionDurationHours',
    'AuthenticationSessions__AllowPersistentPrivilegedSessions'
)
$missingAppSettingFragments = @($requiredAppSettingFragments |
    Where-Object { -not $appSettingsExpression.Contains($_) })
Add-SecurityInvariant `
    -Name 'application-security-settings' `
    -Passed ($missingAppSettingFragments.Count -eq 0) `
    -Expected 'Closed CORS, required MFA roles and 8h/4h nonpersistent privileged sessions'

$queryRules = Get-ResourcesByType `
    'Microsoft.Insights/scheduledQueryRules'
$failedLoginAlert = $queryRules | Where-Object {
    [string] $_.name -match 'failed-login-burst'
} | Select-Object -First 1
$failedLoginCriterion = @($failedLoginAlert.properties.criteria.allOf) |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'failed-login-burst-alert' `
    -Passed (
        $failedLoginAlert.properties.enabled -eq $true -and
        $failedLoginAlert.properties.windowSize -eq 'PT5M' -and
        $failedLoginCriterion.threshold -eq 5 -and
        [string] $failedLoginCriterion.query -match
            'EventType=LoginFailed') `
    -Expected 'Action Group alert for five failed logins in five minutes'

$sensitiveAlert = $queryRules | Where-Object {
    [string] $_.name -match 'sensitive-application-event'
} | Select-Object -First 1
$sensitiveQuery = [string] (
    @($sensitiveAlert.properties.criteria.allOf) |
        Select-Object -First 1
).query
$requiredSensitiveEvents = @(
    'SECURITY_AUDIT',
    'AdministrativeAccessChanged',
    'AccountLocked',
    'HighRiskSession',
    'SessionRevoked'
)
$missingSensitiveEvents = @($requiredSensitiveEvents |
    Where-Object { -not $sensitiveQuery.Contains($_) })
Add-SecurityInvariant `
    -Name 'sensitive-event-alert' `
    -Passed (
        $sensitiveAlert.properties.enabled -eq $true -and
        $missingSensitiveEvents.Count -eq 0) `
    -Expected 'Alerts for audit, access changes, lockout, high risk and revocation'

$diagnostics = Get-ResourcesByType 'Microsoft.Insights/diagnosticSettings'
$frontDoorDiagnostics = $diagnostics | Where-Object {
    $_.name -eq 'frontdoor-security-logs'
} | Select-Object -First 1
$applicationDiagnostics = $diagnostics | Where-Object {
    $_.name -eq 'application-security-logs'
} | Select-Object -First 1
$frontDoorLogCategories = @($frontDoorDiagnostics.properties.logs |
    Where-Object { $_.enabled } |
    ForEach-Object { $_.category })
$applicationLogCategories = @($applicationDiagnostics.properties.logs |
    Where-Object { $_.enabled } |
    ForEach-Object { $_.category })
Add-SecurityInvariant `
    -Name 'security-diagnostics' `
    -Passed (
        $frontDoorLogCategories -contains
            'FrontDoorWebApplicationFirewallLog' -and
        $frontDoorLogCategories -contains 'FrontDoorAccessLog' -and
        $applicationLogCategories -contains 'AppServiceConsoleLogs') `
    -Expected 'WAF, Front Door access and application console logs enabled'

$workspace = Get-ResourcesByType `
        'Microsoft.OperationalInsights/workspaces' |
    Select-Object -First 1
Add-SecurityInvariant `
    -Name 'log-retention' `
    -Passed ($workspace.properties.retentionInDays -ge 90) `
    -Expected 'At least 90 days of Log Analytics retention'

$reportDirectory = Split-Path -Parent $ReportPath
if (-not [string]::IsNullOrWhiteSpace($reportDirectory)) {
    New-Item -ItemType Directory -Path $reportDirectory -Force |
        Out-Null
}

$failedResults = @($results | Where-Object { -not $_.passed })
[pscustomobject]@{
    passed = $failedResults.Count -eq 0
    checkedAtUtc = [DateTime]::UtcNow.ToString('o')
    templatePath = $TemplatePath
    checks = $results
} | ConvertTo-Json -Depth 6 |
    Set-Content -LiteralPath $ReportPath -Encoding utf8

foreach ($failure in $failedResults) {
    Write-Output (
        '::error title=Azure security invariant {0}::{1}' -f
        $failure.name,
        $failure.expected
    )
}

if ($failedResults.Count -gt 0) {
    throw (
        "La plantilla compilada incumple $($failedResults.Count) " +
        'invariantes de seguridad de Azure.'
    )
}

Write-Host (
    "La plantilla compilada cumple $($results.Count) " +
    'invariantes de seguridad de Azure.'
)
