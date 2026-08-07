namespace InterSanCarlos.Infrastructure.Identity;

public sealed class InitialAdminOptions
{
    public const string SectionName = "InitialAdmin";

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string FirstName { get; set; } = "Administrador";

    public string LastName1 { get; set; } = "Inter San Carlos";

    public string? LastName2 { get; set; }
}
