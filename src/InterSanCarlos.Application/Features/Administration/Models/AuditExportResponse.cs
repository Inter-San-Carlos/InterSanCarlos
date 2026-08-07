namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AuditExportResponse(
    byte[] Content,
    string FileName);
