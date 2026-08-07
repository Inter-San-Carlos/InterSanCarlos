namespace InterSanCarlos.Infrastructure.Authentication;

public static class ExternalAuthenticationPropertyKeys
{
    public const string Provider = "isc:external:provider";
    public const string Flow = "isc:external:flow";
    public const string Intent = "isc:external:intent";
    public const string LinkUserId = "isc:external:link-user-id";
    public const string DeviceFingerprint = "isc:external:device-fingerprint";
    public const string DeviceName = "isc:external:device-name";
    public const string RememberMe = "isc:external:remember-me";
    public const string CorrelationId = "isc:external:correlation-id";

    public const string LoginFlow = "login";
    public const string LinkFlow = "link";

    public const string LoginIntent = "login";
    public const string RegisterIntent = "register";
}
