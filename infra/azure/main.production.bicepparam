using './main.bicep'

param environmentName = 'production'
param customDomainHostName = 'www.intersancarlos.com'
param appServiceName = 'replace-with-production-app-name'
param securityAlertEmails = [
  'replace-with-security-alert-email'
]
param globalRequestsPerMinute = 600
param authRequestsPerMinute = 60
