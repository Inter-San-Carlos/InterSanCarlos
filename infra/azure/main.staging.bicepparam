using './main.bicep'

param environmentName = 'staging'
param customDomainHostName = 'staging.intersancarlos.com'
param appServiceName = 'replace-with-staging-app-name'
param securityAlertEmails = [
  'replace-with-security-alert-email'
]
param globalRequestsPerMinute = 600
param authRequestsPerMinute = 60
