namespace InterSanCarlos.Domain.Enums;

public enum GuardianLinkStatus : byte
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Revoked = 4,
    Expired = 5
}
