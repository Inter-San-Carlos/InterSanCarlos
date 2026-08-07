using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Authentication;

namespace InterSanCarlos.Security.Tests;

public sealed class MfaAccessPolicyTests
{
    private readonly MfaPolicyOptions _options = new();

    [Theory]
    [InlineData("super_admin")]
    [InlineData("admin_club")]
    [InlineData("medical_staff")]
    public void RequiredRolesArePrivileged(string role)
    {
        Assert.True(MfaAccessPolicy.IsPrivileged([role], _options));
    }

    [Fact]
    public void PrivilegedUsersAlwaysRequireAChallenge()
    {
        Assert.True(MfaAccessPolicy.RequiresChallenge(
            twoFactorEnabled: true,
            isPrivileged: true,
            riskLevel: SessionRiskLevel.Low,
            options: _options));
    }

    [Fact]
    public void UsersWithoutMfaDoNotReceiveAnUnusableChallenge()
    {
        Assert.False(MfaAccessPolicy.RequiresChallenge(
            twoFactorEnabled: false,
            isPrivileged: false,
            riskLevel: SessionRiskLevel.Critical,
            options: _options));
    }
}
