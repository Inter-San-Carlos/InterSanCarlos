targetScope = 'resourceGroup'

@allowed([
  'staging'
  'production'
])
param environmentName string

param location string = resourceGroup().location

@description('Public custom domain served by Azure Front Door, without protocol or path.')
param customDomainHostName string

@description('Existing Azure App Service that hosts the application origin.')
param appServiceName string

@minLength(1)
@description('Operational recipients for Azure Monitor security alerts.')
param securityAlertEmails array

@secure()
@description('Optional corporate webhook endpoints for Azure Monitor security alerts. Supply at deployment time, never in source control.')
param securityAlertWebhookConfig object = {}

@minValue(10)
@maxValue(10000)
param globalRequestsPerMinute int = 600

@minValue(5)
@maxValue(1000)
param authRequestsPerMinute int = 60

param tags object = {
  application: 'InterSanCarlos'
  environment: environmentName
  managedBy: 'Bicep'
}

var suffix = uniqueString(subscription().id, resourceGroup().id, environmentName)
var profileName = 'afd-isc-${environmentName}-${suffix}'
var endpointName = 'isc-${environmentName}-${suffix}'
var originGroupName = 'isc-origin-group'
var originName = 'isc-origin'
var routeName = 'isc-route'
var customDomainName = 'isc-domain'
var wafPolicyName = 'waf-isc-${environmentName}-${suffix}'
var workspaceName = 'log-isc-${environmentName}-${suffix}'
var actionGroupName = 'ag-isc-security-${environmentName}'
var workbookName = guid(resourceGroup().id, environmentName, 'isc-security-workbook')
var securityAlertWebhooks = securityAlertWebhookConfig.?uris ?? []

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: workspaceName
  location: location
  tags: tags
  properties: {
    retentionInDays: 90
    sku: {
      name: 'PerGB2018'
    }
  }
}

resource actionGroup 'Microsoft.Insights/actionGroups@2023-01-01' = {
  name: actionGroupName
  location: 'global'
  tags: tags
  properties: {
    enabled: true
    groupShortName: 'ISC-Sec'
    emailReceivers: [for (email, index) in securityAlertEmails: {
      name: 'security-${index}'
      emailAddress: email
      useCommonAlertSchema: true
    }]
    webhookReceivers: [for (webhook, index) in securityAlertWebhooks: {
      name: 'security-webhook-${index}'
      serviceUri: webhook
      useCommonAlertSchema: true
    }]
  }
}

resource appService 'Microsoft.Web/sites@2024-04-01' existing = {
  name: appServiceName
}

resource profile 'Microsoft.Cdn/profiles@2024-09-01' = {
  name: profileName
  location: 'global'
  tags: tags
  sku: {
    name: 'Premium_AzureFrontDoor'
  }
}

resource endpoint 'Microsoft.Cdn/profiles/afdEndpoints@2024-09-01' = {
  parent: profile
  name: endpointName
  location: 'global'
  tags: tags
  properties: {
    enabledState: 'Enabled'
  }
}

resource originGroup 'Microsoft.Cdn/profiles/originGroups@2024-09-01' = {
  parent: profile
  name: originGroupName
  properties: {
    healthProbeSettings: {
      probeIntervalInSeconds: 60
      probePath: '/health'
      probeProtocol: 'Https'
      probeRequestType: 'GET'
    }
    loadBalancingSettings: {
      additionalLatencyInMilliseconds: 50
      sampleSize: 4
      successfulSamplesRequired: 3
    }
    sessionAffinityState: 'Disabled'
  }
}

resource origin 'Microsoft.Cdn/profiles/originGroups/origins@2024-09-01' = {
  parent: originGroup
  name: originName
  properties: {
    enabledState: 'Enabled'
    enforceCertificateNameCheck: true
    hostName: appService.properties.defaultHostName
    httpPort: 80
    httpsPort: 443
    originHostHeader: appService.properties.defaultHostName
    priority: 1
    weight: 1000
  }
}

resource appSecurityConfiguration 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: appService
  name: 'web'
  properties: {
    alwaysOn: true
    ftpsState: 'Disabled'
    http20Enabled: true
    httpLoggingEnabled: true
    ipSecurityRestrictionsDefaultAction: 'Deny'
    minTlsVersion: '1.2'
    scmIpSecurityRestrictionsUseMain: true
    ipSecurityRestrictions: [
      {
        name: 'Allow specific Azure Front Door'
        description: 'Blocks direct origin bypass and requires this Front Door profile ID.'
        action: 'Allow'
        priority: 100
        tag: 'ServiceTag'
        ipAddress: 'AzureFrontDoor.Backend'
        headers: {
          'x-azure-fdid': [
            profile.properties.frontDoorId
          ]
        }
      }
    ]
  }
}

resource appSecuritySettings 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: appService
  name: 'appsettings'
  properties: union(
    list('${appService.id}/config/appsettings', '2024-04-01').properties,
    {
      ASPNETCORE_ENVIRONMENT: environmentName == 'production' ? 'Production' : 'Staging'
      AllowedHosts: '${customDomainHostName};${appService.properties.defaultHostName}'
      Cors__Enabled: 'false'
      LocalRegistration__PublicBaseUrl: 'https://${customDomainHostName}'
      ExternalAuthentication__FrontendBaseUrl: 'https://${customDomainHostName}'
      MfaPolicy__RequireMfaForHighRiskSessions: 'true'
      MfaPolicy__RequiredRoles__0: 'super_admin'
      MfaPolicy__RequiredRoles__1: 'admin_club'
      MfaPolicy__RequiredRoles__2: 'medical_staff'
      MfaPolicy__RecoveryCodeCount: '10'
      MfaPolicy__ChallengeDurationMinutes: '5'
      MfaPolicy__MaximumChallengeAttempts: '5'
      AuthenticationSessions__SessionDurationHours: '8'
      AuthenticationSessions__PrivilegedSessionDurationHours: '4'
      AuthenticationSessions__AllowPersistentPrivilegedSessions: 'false'
      DatabaseInitialization__SeedInitialData: 'false'
    }
  )
}

resource customDomain 'Microsoft.Cdn/profiles/customDomains@2025-04-15' = {
  parent: profile
  name: customDomainName
  properties: {
    hostName: customDomainHostName
    tlsSettings: {
      certificateType: 'ManagedCertificate'
      cipherSuiteSetType: 'TLS12_2023'
    }
  }
}

resource route 'Microsoft.Cdn/profiles/afdEndpoints/routes@2024-09-01' = {
  parent: endpoint
  name: routeName
  dependsOn: [origin]
  properties: {
    customDomains: [
      {
        id: customDomain.id
      }
    ]
    enabledState: 'Enabled'
    forwardingProtocol: 'HttpsOnly'
    httpsRedirect: 'Enabled'
    linkToDefaultDomain: 'Disabled'
    originGroup: {
      id: originGroup.id
    }
    patternsToMatch: [
      '/*'
    ]
    supportedProtocols: [
      'Http'
      'Https'
    ]
  }
}

resource wafPolicy 'Microsoft.Network/FrontDoorWebApplicationFirewallPolicies@2025-11-01' = {
  name: wafPolicyName
  location: 'global'
  tags: tags
  sku: {
    name: 'Premium_AzureFrontDoor'
  }
  properties: {
    policySettings: {
      enabledState: 'Enabled'
      mode: 'Prevention'
      requestBodyCheck: 'Enabled'
      customBlockResponseStatusCode: 403
      logScrubbing: {
        state: 'Enabled'
        scrubbingRules: [
          {
            matchVariable: 'RequestCookieNames'
            selector: '*'
            selectorMatchOperator: 'EqualsAny'
            state: 'Enabled'
          }
          {
            matchVariable: 'RequestHeaderNames'
            selector: 'Authorization'
            selectorMatchOperator: 'Equals'
            state: 'Enabled'
          }
        ]
      }
    }
    managedRules: {
      managedRuleSets: [
        {
          ruleSetAction: 'Block'
          ruleSetType: 'Microsoft_DefaultRuleSet'
          ruleSetVersion: '2.1'
        }
        {
          ruleSetAction: 'Block'
          ruleSetType: 'Microsoft_BotManagerRuleSet'
          ruleSetVersion: '1.1'
        }
      ]
    }
    customRules: {
      rules: [
        {
          name: 'GlobalRateLimit'
          priority: 10
          enabledState: 'Enabled'
          ruleType: 'RateLimitRule'
          rateLimitDurationInMinutes: 1
          rateLimitThreshold: globalRequestsPerMinute
          action: 'Block'
          matchConditions: [
            {
              matchVariable: 'RemoteAddr'
              operator: 'IPMatch'
              negateCondition: false
              matchValue: [
                '0.0.0.0/0'
                '::/0'
              ]
              transforms: []
            }
          ]
        }
        {
          name: 'AuthenticationRateLimit'
          priority: 5
          enabledState: 'Enabled'
          ruleType: 'RateLimitRule'
          rateLimitDurationInMinutes: 1
          rateLimitThreshold: authRequestsPerMinute
          action: 'Block'
          matchConditions: [
            {
              matchVariable: 'RequestUri'
              operator: 'BeginsWith'
              negateCondition: false
              matchValue: [
                '/api/auth/'
              ]
              transforms: [
                'Lowercase'
              ]
            }
          ]
        }
      ]
    }
  }
}

resource securityPolicy 'Microsoft.Cdn/profiles/securityPolicies@2024-09-01' = {
  parent: profile
  name: 'isc-waf-association'
  properties: {
    parameters: {
      type: 'WebApplicationFirewall'
      wafPolicy: {
        id: wafPolicy.id
      }
      associations: [
        {
          domains: [
            {
              id: customDomain.id
            }
          ]
          patternsToMatch: [
            '/*'
          ]
        }
      ]
    }
  }
}

resource diagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: profile
  name: 'frontdoor-security-logs'
  properties: {
    workspaceId: logAnalytics.id
    logs: [
      {
        category: 'FrontDoorAccessLog'
        enabled: true
      }
      {
        category: 'FrontDoorHealthProbeLog'
        enabled: true
      }
      {
        category: 'FrontDoorWebApplicationFirewallLog'
        enabled: true
      }
    ]
    metrics: [
      {
        category: 'AllMetrics'
        enabled: true
      }
    ]
  }
}

resource appDiagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: appService
  name: 'application-security-logs'
  properties: {
    workspaceId: logAnalytics.id
    logs: [
      {
        category: 'AppServiceConsoleLogs'
        enabled: true
      }
      {
        category: 'AppServiceHTTPLogs'
        enabled: true
      }
      {
        category: 'AppServiceAuditLogs'
        enabled: true
      }
      {
        category: 'AppServiceIPSecAuditLogs'
        enabled: true
      }
      {
        category: 'AppServicePlatformLogs'
        enabled: true
      }
    ]
  }
}

resource wafBlockSpikeAlert 'Microsoft.Insights/scheduledQueryRules@2023-12-01' = {
  name: 'isc-waf-block-spike-${environmentName}'
  location: location
  tags: tags
  properties: {
    displayName: 'Inter San Carlos - WAF block spike (${environmentName})'
    description: 'Alerts when Front Door WAF blocks at least 50 requests in five minutes.'
    severity: 1
    enabled: true
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    scopes: [
      logAnalytics.id
    ]
    criteria: {
      allOf: [
        {
          query: 'AzureDiagnostics | where Category == "FrontDoorWebApplicationFirewallLog" | where action_s =~ "Block"'
          timeAggregation: 'Count'
          operator: 'GreaterThanOrEqual'
          threshold: 50
          dimensions: []
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
    autoMitigate: true
  }
}

resource originHealthAlert 'Microsoft.Insights/metricAlerts@2018-03-01' = {
  name: 'isc-origin-health-${environmentName}'
  location: 'global'
  tags: tags
  properties: {
    description: 'Alerts when Azure Front Door origin health drops below 100 percent.'
    severity: 1
    enabled: true
    scopes: [
      profile.id
    ]
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          name: 'OriginHealth'
          metricNamespace: 'Microsoft.Cdn/profiles'
          metricName: 'OriginHealthPercentage'
          operator: 'LessThan'
          threshold: 100
          timeAggregation: 'Average'
          criterionType: 'StaticThresholdCriterion'
        }
      ]
    }
    actions: [
      {
        actionGroupId: actionGroup.id
      }
    ]
  }
}

resource sensitiveApplicationEventAlert 'Microsoft.Insights/scheduledQueryRules@2023-12-01' = {
  name: 'isc-sensitive-application-event-${environmentName}'
  location: location
  tags: tags
  properties: {
    displayName: 'Inter San Carlos - sensitive security event (${environmentName})'
    description: 'Alerts on administrative changes, lockouts and high-risk sessions emitted by the API.'
    severity: 1
    enabled: true
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    scopes: [
      logAnalytics.id
    ]
    criteria: {
      allOf: [
        {
          query: 'AzureDiagnostics | where Category == "AppServiceConsoleLogs" | extend SecurityMessage = strcat(tostring(column_ifexists("ResultDescription", "")), tostring(column_ifexists("Message", ""))) | where SecurityMessage has "SECURITY_AUDIT" or SecurityMessage has "AdministrativeAccessChanged" or SecurityMessage has "AccountLocked" or SecurityMessage has "HighRiskSession" or SecurityMessage has "SessionRevoked"'
          timeAggregation: 'Count'
          operator: 'GreaterThanOrEqual'
          threshold: 1
          dimensions: []
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
    autoMitigate: true
  }
}

resource failedLoginBurstAlert 'Microsoft.Insights/scheduledQueryRules@2023-12-01' = {
  name: 'isc-failed-login-burst-${environmentName}'
  location: location
  tags: tags
  properties: {
    displayName: 'Inter San Carlos - failed login burst (${environmentName})'
    description: 'Alerts when five or more failed login events are emitted within five minutes.'
    severity: 1
    enabled: true
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    scopes: [
      logAnalytics.id
    ]
    criteria: {
      allOf: [
        {
          query: 'AzureDiagnostics | where Category == "AppServiceConsoleLogs" | extend SecurityMessage = strcat(tostring(column_ifexists("ResultDescription", "")), tostring(column_ifexists("Message", ""))) | where SecurityMessage has "SECURITY_EVENT" and SecurityMessage has "EventType=LoginFailed"'
          timeAggregation: 'Count'
          operator: 'GreaterThanOrEqual'
          threshold: 5
          dimensions: []
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
    autoMitigate: true
  }
}

resource securityWorkbook 'Microsoft.Insights/workbooks@2023-06-01' = {
  name: workbookName
  location: location
  kind: 'shared'
  tags: tags
  properties: {
    displayName: 'Inter San Carlos - Security Operations (${environmentName})'
    description: 'Authentication, administrative audit, WAF and perimeter health evidence.'
    category: 'workbook'
    sourceId: logAnalytics.id
    serializedData: string({
      version: 'Notebook/1.0'
      isLocked: false
      fallbackResourceIds: [
        logAnalytics.id
      ]
      items: [
        {
          type: 1
          name: 'overview'
          content: {
            json: '# Inter San Carlos - Security Operations\nUse this workbook with the GitHub security artifacts and TLS workflow evidence described in the runbook.'
          }
        }
        {
          type: 3
          name: 'sensitive-application-events'
          content: {
            version: 'KqlItem/1.0'
            title: 'Sensitive authentication and administrative events'
            query: 'AzureDiagnostics | where Category == "AppServiceConsoleLogs" | extend SecurityMessage = strcat(tostring(column_ifexists("ResultDescription", "")), tostring(column_ifexists("Message", ""))) | where SecurityMessage has "SECURITY_AUDIT" or SecurityMessage has "SECURITY_ALERT" or SecurityMessage has "SECURITY_EVENT" | summarize Events=count() by bin(TimeGenerated, 1h) | order by TimeGenerated desc'
            size: 0
            timeContext: {
              durationMs: 604800000
            }
            queryType: 0
            resourceType: 'microsoft.operationalinsights/workspaces'
          }
        }
        {
          type: 3
          name: 'waf-blocks'
          content: {
            version: 'KqlItem/1.0'
            title: 'WAF blocks by rule'
            query: 'AzureDiagnostics | where Category == "FrontDoorWebApplicationFirewallLog" | where action_s =~ "Block" | summarize Blocks=count() by ruleName_s, bin(TimeGenerated, 1h) | order by Blocks desc'
            size: 0
            timeContext: {
              durationMs: 604800000
            }
            queryType: 0
            resourceType: 'microsoft.operationalinsights/workspaces'
          }
        }
        {
          type: 3
          name: 'front-door-status'
          content: {
            version: 'KqlItem/1.0'
            title: 'Front Door response status'
            query: 'AzureDiagnostics | where Category == "FrontDoorAccessLog" | summarize Requests=count() by httpStatusCode_s, bin(TimeGenerated, 1h) | order by TimeGenerated desc'
            size: 0
            timeContext: {
              durationMs: 86400000
            }
            queryType: 0
            resourceType: 'microsoft.operationalinsights/workspaces'
          }
        }
      ]
    })
  }
}

output frontDoorHostName string = endpoint.properties.hostName
output customDomainValidationToken string = customDomain.properties.validationProperties.validationToken
output logAnalyticsWorkspaceId string = logAnalytics.id
output securityActionGroupId string = actionGroup.id
output securityWorkbookId string = securityWorkbook.id
output azureFrontDoorId string = profile.properties.frontDoorId
