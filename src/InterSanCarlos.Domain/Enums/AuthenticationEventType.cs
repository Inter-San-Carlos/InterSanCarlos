namespace InterSanCarlos.Domain.Enums;

public enum AuthenticationEventType
{
    LoginSucceeded = 1,
    LoginFailed = 2,
    Logout = 3,
    AccountLocked = 4,
    PasswordChanged = 5,
    PasswordReset = 6,
    MfaChallenge = 7,
    SessionRevoked = 8,
    PasskeyRegistered = 9,
    PasskeyRemoved = 10,
    RecoveryCodeUsed = 11,
    ExternalLoginSucceeded = 12,
    ExternalLoginFailed = 13,
    ExternalLoginLinked = 14,
    ExternalLoginUnlinked = 15,
    RegistrationSucceeded = 16,
    RegistrationFailed = 17,
    EmailConfirmed = 18,
    EmailConfirmationFailed = 19
}
