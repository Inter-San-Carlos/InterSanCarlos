namespace InterSanCarlos.Application.Features.Authentication.Models;

public enum ExternalAuthenticationOutcome
{
    Success = 1,
    LinkSucceeded = 2,
    ProviderNotEnabled = 3,
    ProviderMismatch = 4,
    ExternalIdentityUnavailable = 5,
    EmailMissing = 6,
    ExistingEmailConflict = 7,
    UserInactive = 8,
    UserProvisioningFailed = 9,
    LinkConflict = 10,
    InvalidLinkState = 11,
    AutoProvisioningDisabled = 12,
    MfaRequired = 13
}
