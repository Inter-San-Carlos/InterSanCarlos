namespace InterSanCarlos.Application.Features.Authentication.Models;

public enum AuthenticationOutcome
{
    Success = 1,
    InvalidCredentials = 2,
    LockedOut = 3,
    Inactive = 4,
    NotAllowed = 5,
    RequiresTwoFactor = 6,
    SessionInvalid = 7,
    NotFound = 8,
    EmailNotConfirmed = 9,
    EmailAlreadyInUse = 10,
    IdentificationAlreadyInUse = 11,
    RegistrationFailed = 12,
    InvalidToken = 13,
    AlreadyCompleted = 14,
    MfaEnrollmentRequired = 15,
    MfaChallengeInvalid = 16
}
