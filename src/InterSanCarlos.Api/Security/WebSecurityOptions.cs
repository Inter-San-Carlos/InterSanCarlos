namespace InterSanCarlos.Api.Security;

public sealed class WebSecurityOptions
{
    public const string SectionName = "WebSecurity";

    public string[] ConnectSources { get; set; } = [];
}
