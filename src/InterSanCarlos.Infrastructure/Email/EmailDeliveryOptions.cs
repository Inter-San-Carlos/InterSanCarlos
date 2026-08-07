namespace InterSanCarlos.Infrastructure.Email;

public sealed class EmailDeliveryOptions
{
    public const string SectionName = "EmailDelivery";

    public string FromName { get; set; } = "Inter San Carlos";

    public string? FromAddress { get; set; }

    public SmtpDeliveryOptions Smtp { get; set; } = new();
}

public sealed class SmtpDeliveryOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string? UserName { get; set; }

    public string? Password { get; set; }
}
