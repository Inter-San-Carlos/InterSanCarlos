namespace InterSanCarlos.Application.Features.Authentication.Models;

public sealed record AuthenticationResult<T>(
    AuthenticationOutcome Outcome,
    T? Value,
    string Message)
{
    public bool Succeeded => Outcome == AuthenticationOutcome.Success;

    public static AuthenticationResult<T> Success(T value) =>
        new(AuthenticationOutcome.Success, value, string.Empty);

    public static AuthenticationResult<T> Failure(
        AuthenticationOutcome outcome,
        string message) =>
        new(outcome, default, message);
}
